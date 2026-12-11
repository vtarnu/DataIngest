using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class SamContractAwardsClient(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<SamContractAwardsClient> logger)
{
    private const string ApiEndpoint = "https://api.sam.gov/contract-awards/v1/search";
    private static readonly JsonSerializerOptions ResponseJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new SamContractAwardStringConverter() }
    };

    public async Task<GetSamContractAwardsResponse> GetSamContractAwardsAsync(
        GetSamContractAwardsInput input,
        CancellationToken cancellationToken,
        string? apiRoles = null)
    {
        using var request = CreateRequest(input, apiRoles, requireContractIdSection: true);
        logger.LogInformation("Sending SAM.gov contract-awards request GET {RequestUri}", RedactApiKey(request.RequestUri!.ToString()));
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var response = await httpClient.SendAsync(request, cancellationToken);
        EnsureSuccessStatusCode(response);
        EnsureMediaType(response, "application/json");

        var result = await response.Content.ReadFromJsonAsync<GetSamContractAwardsResponse>(ResponseJsonOptions, cancellationToken)
            ?? throw new HttpRequestException(
                "SAM.gov returned an empty contract-awards response.",
                null,
                HttpStatusCode.BadGateway);
        logger.LogInformation(
            "SAM.gov contract-awards response returned {RecordCount} records at offset {Offset}, limit {Limit}, in {ElapsedMilliseconds} ms",
            result.AwardSummary.Count, input.Offset, input.Limit, stopwatch.ElapsedMilliseconds);
        return result;
    }

    public async Task<string> GetSamContractAwardsCsvAsync(
        GetSamContractAwardsInput input,
        CancellationToken cancellationToken,
        string? apiRoles = null)
    {
        using var request = CreateRequest(input, apiRoles);
        logger.LogInformation("Sending SAM.gov contract-awards CSV request GET {RequestUri}", RedactApiKey(request.RequestUri!.ToString()));
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var response = await httpClient.SendAsync(request, cancellationToken);
        EnsureSuccessStatusCode(response);
        EnsureMediaType(response, "text/csv");
        var csv = await response.Content.ReadAsStringAsync(cancellationToken);
        logger.LogInformation("SAM.gov contract-awards CSV response returned {CharacterCount} characters in {ElapsedMilliseconds} ms", csv.Length, stopwatch.ElapsedMilliseconds);
        return csv;
    }

    private HttpRequestMessage CreateRequest(
        GetSamContractAwardsInput input,
        string? apiRoles,
        bool requireContractIdSection = false)
    {
        var apiKey = configuration["SAM_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Configure the SAM_API_KEY environment variable with a SAM.gov public API key.");
        }

        var query = new Dictionary<string, string>
        {
            ["api_key"] = apiKey,
            ["limit"] = input.Limit.ToString(CultureInfo.InvariantCulture),
            ["offset"] = input.Offset.ToString(CultureInfo.InvariantCulture)
        };

        foreach (var property in typeof(GetSamContractAwardsInput).GetProperties())
        {
            var parameter = property.GetCustomAttributes(typeof(SamContractAwardsQueryAttribute), false)
                .Cast<SamContractAwardsQueryAttribute>()
                .SingleOrDefault();
            if (parameter is null)
            {
                continue;
            }

            var value = property.GetValue(input);
            if (value is string text && !string.IsNullOrWhiteSpace(text))
            {
                query[parameter.Name] = text;
            }
        }

        if (requireContractIdSection && !string.IsNullOrWhiteSpace(input.IncludeSections))
        {
            var sections = query["includeSections"]
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            if (!sections.Contains("contractId", StringComparer.OrdinalIgnoreCase))
            {
                sections.Add("contractId");
            }

            query["includeSections"] = string.Join(',', sections);
        }

        var queryString = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        var request = new HttpRequestMessage(HttpMethod.Get, $"{ApiEndpoint}?{queryString}");
        request.Headers.Accept.ParseAdd(
            string.Equals(input.Format, "csv", StringComparison.OrdinalIgnoreCase) ? "text/csv" : "application/json");
        if (!string.IsNullOrWhiteSpace(apiRoles))
        {
            request.Headers.Add("x-Api-Roles", apiRoles);
        }

        return request;
    }

    private static string RedactApiKey(string requestUri) =>
        System.Text.RegularExpressions.Regex.Replace(requestUri, "([?&]api_key=)[^&]*", "$1[REDACTED]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static void EnsureSuccessStatusCode(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException("SAM.gov contract-awards API returned an unsuccessful response.", null, response.StatusCode);
        }
    }

    private static void EnsureMediaType(HttpResponseMessage response, string expectedMediaType)
    {
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, expectedMediaType, StringComparison.OrdinalIgnoreCase))
        {
            throw new HttpRequestException(
                $"SAM.gov returned an unexpected contract-awards media type; expected {expectedMediaType}.",
                null,
                HttpStatusCode.BadGateway);
        }
    }
}
