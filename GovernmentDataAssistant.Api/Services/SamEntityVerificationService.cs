using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Models.Users;

namespace GovernmentDataAssistant.Api.Services;

public sealed class SamEntityVerificationService : IDisposable
{
    private const string EntityEndpoint = "https://api.sam.gov/entity-information/v3/entities";
    private readonly HttpClient httpClient = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    });
    private readonly IConfiguration configuration;
    private readonly SamEntityRepository repository;
    private readonly ILogger<SamEntityVerificationService> logger;

    public SamEntityVerificationService(
        IConfiguration configuration,
        SamEntityRepository repository,
        ILogger<SamEntityVerificationService> logger)
    {
        this.configuration = configuration;
        this.repository = repository;
        this.logger = logger;
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("GovernmentDataAssistant.Api/1.0");
        httpClient.Timeout = TimeSpan.FromSeconds(90);
    }

    public async Task<SamEntityVerificationResponse> VerifyAsync(
        string uei, CancellationToken cancellationToken, SamEntityRefreshClaim? refreshClaim = null)
    {
        var normalizedUei = uei.Trim().ToUpperInvariant();
        if (normalizedUei.Length != 12 || normalizedUei.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new ArgumentException("UEI must contain exactly 12 letters or digits.", nameof(uei));
        }

        var apiKey = configuration["SAM_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Configure SAM_API_KEY through a secure configuration provider to enable SAM entity verification.");
        }

        var requestUri = $"{EntityEndpoint}?ueiSAM={Uri.EscapeDataString(normalizedUei)}&samRegistered=Yes&api_key={Uri.EscapeDataString(apiKey)}";
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Calling SAM.gov entity verification.");
        HttpResponseMessage response;
        try
        {
            response = await httpClient.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "SAM.gov entity verification was canceled after {ElapsedMilliseconds} ms.",
                stopwatch.ElapsedMilliseconds);
            throw;
        }
        catch (OperationCanceledException exception)
        {
            logger.LogError(
                "SAM.gov entity verification timed out after {ElapsedMilliseconds} ms ({ExceptionType}).",
                stopwatch.ElapsedMilliseconds,
                exception.GetType().Name);
            throw new TimeoutException("SAM.gov entity verification request timed out.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(
                "SAM.gov entity verification failed after {ElapsedMilliseconds} ms with HTTP status {StatusCode}.",
                stopwatch.ElapsedMilliseconds,
                exception.StatusCode);
            throw new HttpRequestException("SAM.gov entity verification request failed.", null, exception.StatusCode);
        }

        using var responseLifetime = response;
        logger.LogInformation(
            "SAM.gov entity verification returned HTTP {StatusCode} in {ElapsedMilliseconds} ms.",
            (int)response.StatusCode,
            stopwatch.ElapsedMilliseconds);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("SAM.gov entity verification returned a non-success status.");
            throw new HttpRequestException(
                $"SAM.gov entity verification returned HTTP {(int)response.StatusCode} ({response.StatusCode}).",
                null,
                response.StatusCode);
        }

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var entity = FindEntityResponse(document.RootElement, normalizedUei);
        if (entity is null)
        {
            logger.LogInformation("SAM.gov returned no matching entity.");
            return new SamEntityVerificationResponse(false, null, normalizedUei, null, null, null, false, null);
        }

        var registration = FindEntity(entity.Value, normalizedUei)
            ?? throw new InvalidDataException("SAM.gov omitted the matching entity registration.");
        var legalBusinessName = FindStringProperty(registration, "legalBusinessName");
        var registrationStatus = FindStringProperty(registration, "registrationStatus")
            ?? FindStringProperty(registration, "samExtractCode");
        var cageCode = FindStringProperty(registration, "cageCode");
        if (string.IsNullOrWhiteSpace(legalBusinessName) || string.IsNullOrWhiteSpace(registrationStatus))
        {
            throw new InvalidDataException("SAM.gov returned an entity without a legal business name or registration status; it was not stored as verified.");
        }

        var isActive = registrationStatus.Equals("A", StringComparison.OrdinalIgnoreCase)
            || registrationStatus.Equals("Active", StringComparison.OrdinalIgnoreCase);
        var (hasPrimaryNaics, primaryNaics) = GetPrimaryNaics(entity.Value);
        var verifiedUtc = DateTime.UtcNow;
        var samEntityId = await repository.UpsertVerifiedEntityAsync(
            normalizedUei,
            legalBusinessName,
            cageCode,
            registrationStatus,
            isActive,
            verifiedUtc,
            primaryNaics,
            hasPrimaryNaics,
            refreshClaim,
            cancellationToken);

        logger.LogInformation(
            "SAM.gov entity verification matched an entity with active registration: {IsActiveRegistration}.",
            isActive);
        return new SamEntityVerificationResponse(
            true,
            samEntityId,
            normalizedUei,
            legalBusinessName,
            cageCode,
            registrationStatus,
            isActive,
            verifiedUtc);
    }

    public void Dispose() => httpClient.Dispose();

    private static JsonElement? FindEntityResponse(JsonElement root, string expectedUei)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !TryGetProperty(root, "totalRecords", out var total)
            || !TryGetRecordCount(total, out var count)
            || count < 0)
            throw new InvalidDataException("SAM.gov returned an invalid entity response.");

        var hasEntities = TryGetProperty(root, "entityData", out var entities);
        if (count == 0)
        {
            if (hasEntities && entities.ValueKind != JsonValueKind.Null
                && (entities.ValueKind != JsonValueKind.Array || entities.GetArrayLength() != 0))
                throw new InvalidDataException("SAM.gov returned inconsistent entity results.");
            return null;
        }

        if (!hasEntities || entities.ValueKind != JsonValueKind.Array || entities.GetArrayLength() == 0)
            throw new InvalidDataException("SAM.gov omitted entity data from a nonempty response.");

        foreach (var item in entities.EnumerateArray())
        {
            if (FindEntity(item, expectedUei) is not null)
                return item;
        }
        throw new InvalidDataException("SAM.gov returned entities that do not match the requested UEI.");
    }

    private static (bool HasValue, string? Value) GetPrimaryNaics(JsonElement entity)
    {
        if (entity.ValueKind != JsonValueKind.Object
            || !TryGetProperty(entity, "assertions", out var assertions) || assertions.ValueKind != JsonValueKind.Object
            || !TryGetProperty(assertions, "goodsAndServices", out var goods) || goods.ValueKind != JsonValueKind.Object
            || !TryGetProperty(goods, "primaryNaics", out var value))
            return (false, null);
        if (value.ValueKind == JsonValueKind.Null)
            return (true, null);
        var naics = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (naics is null)
            throw new InvalidDataException("SAM.gov returned an invalid primary NAICS code.");
        naics = naics.Trim();
        if (naics.Length == 0)
            return (true, null);
        if (naics.Length != 6 || naics.Any(character => !char.IsAsciiDigit(character)))
            throw new InvalidDataException("SAM.gov returned an invalid primary NAICS code.");
        return (true, naics);
    }

    private static bool TryGetRecordCount(JsonElement element, out long count)
    {
        if (element.ValueKind == JsonValueKind.Number)
            return element.TryGetInt64(out count);
        if (element.ValueKind == JsonValueKind.String)
            return long.TryParse(element.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out count);
        count = 0;
        return false;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static JsonElement? FindEntity(JsonElement element, string expectedUei)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (TryGetStringProperty(element, "ueiSAM", out var foundUei)
                && string.Equals(foundUei, expectedUei, StringComparison.OrdinalIgnoreCase))
            {
                return element;
            }

            foreach (var property in element.EnumerateObject())
            {
                var match = FindEntity(property.Value, expectedUei);
                if (match is not null)
                {
                    return match;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var match = FindEntity(item, expectedUei);
                if (match is not null)
                {
                    return match;
                }
            }
        }

        return null;
    }

    private static string? FindStringProperty(JsonElement element, string propertyName)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase)
                    && TryGetScalarString(property.Value, out var value))
                {
                    return value;
                }

                var nested = FindStringProperty(property.Value, propertyName);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindStringProperty(item, propertyName);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private static bool TryGetStringProperty(JsonElement element, string name, out string value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                && TryGetScalarString(property.Value, out value))
            {
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static bool TryGetScalarString(JsonElement element, out string value)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            value = element.GetString() ?? string.Empty;
            return value.Length > 0;
        }

        if (element.ValueKind == JsonValueKind.Number)
        {
            value = element.GetRawText();
            return true;
        }

        value = string.Empty;
        return false;
    }
}
