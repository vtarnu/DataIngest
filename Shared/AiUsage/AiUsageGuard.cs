using System.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

namespace AiUsage;

public class AiUsageUnavailableException(string reason, Exception? inner = null) : Exception(reason, inner);
public enum AiUsageLimitReason { Rate, Budget, Company }
public sealed class AiUsageLimitException(string reason, AiUsageLimitReason limitReason) : AiUsageUnavailableException(reason)
{
    public AiUsageLimitReason LimitReason { get; } = limitReason;
}

public sealed class AiUsageStore(string connectionString)
{
    public async Task<Guid> ReserveAsync(string deployment, string kind, int inputTokenEstimate,
        int outputTokenLimit, CancellationToken cancellationToken, Guid? companyProfileId = null)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DECLARE @lockResult INT;
            EXEC @lockResult = sys.sp_getapplock @Resource = N'AiUsageBudget',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @lockResult < 0 THROW 50200, 'Unable to acquire the AI usage lock.', 1;

            DECLARE @daily DECIMAL(19,8), @monthly DECIMAL(19,8), @rpm INT, @companyLimit INT,
                @inputRate DECIMAL(19,8), @outputRate DECIMAL(19,8);
            SELECT @daily = DailyLimitUsd, @monthly = MonthlyLimitUsd, @rpm = RequestsPerMinute,
                @companyLimit = ScoresPerCompanyPerDay
            FROM dbo.AiUsagePolicy WHERE Id = 1;
            SELECT @inputRate = InputUsdPerMillion, @outputRate = OutputUsdPerMillion
            FROM dbo.AiDeploymentPrices WHERE DeploymentName = @deployment AND RequestKind = @kind;
            IF @daily IS NULL OR @monthly IS NULL OR @rpm IS NULL OR @companyLimit IS NULL
                THROW 50201, 'AI usage policy is not configured.', 1;
            IF @inputRate IS NULL OR @outputRate IS NULL
                THROW 50202, 'AI deployment pricing is not configured.', 1;
            IF @companyLimit > 50 SET @companyLimit = 50;

            DECLARE @now DATETIME2 = SYSUTCDATETIME();
            DECLARE @day DATETIME2 = CONVERT(DATE, @now);
            DECLARE @month DATETIME2 = DATEFROMPARTS(YEAR(@now), MONTH(@now), 1);
            DECLARE @dayUsed DECIMAL(19,8), @monthUsed DECIMAL(19,8), @recent INT;
            SELECT @dayUsed = UsedUsd FROM dbo.AiUsagePeriods WHERE PeriodKind = 'D' AND PeriodStart = @day;
            SELECT @monthUsed = UsedUsd FROM dbo.AiUsagePeriods WHERE PeriodKind = 'M' AND PeriodStart = @month;
            SET @dayUsed = COALESCE(@dayUsed, 0);
            SET @monthUsed = COALESCE(@monthUsed, 0);
            SELECT @recent = COUNT(*) FROM dbo.AiUsageRequests WHERE StartedUtc > DATEADD(SECOND, -60, @now);

            DECLARE @reservation DECIMAL(19,8) = CONVERT(DECIMAL(19,8),
                CEILING((@inputTokens * @inputRate + @outputTokens * @outputRate) * 100) / 100000000.0);
            IF @recent >= @rpm
            BEGIN
                COMMIT;
                SELECT 'rate';
                RETURN;
            END;
            IF @companyProfileId IS NOT NULL AND
                (SELECT COUNT_BIG(*) FROM dbo.AiUsageRequests
                 WHERE CompanyProfileId = @companyProfileId AND StartedUtc >= @day
                   AND (ActualUsd IS NULL OR ActualUsd > 0)) >= @companyLimit
            BEGIN
                COMMIT;
                SELECT 'company';
                RETURN;
            END;
            IF @dayUsed + @reservation > @daily OR @monthUsed + @reservation > @monthly
            BEGIN
                COMMIT;
                SELECT 'budget';
                RETURN;
            END;
            INSERT dbo.AiUsageRequests
                (Id, StartedUtc, DeploymentName, CompanyProfileId, InputUsdPerMillion, OutputUsdPerMillion, ReservedUsd)
            VALUES (@id, @now, @deployment, @companyProfileId, @inputRate, @outputRate, @reservation);
            IF NOT EXISTS (SELECT 1 FROM dbo.AiUsagePeriods WHERE PeriodKind = 'D' AND PeriodStart = @day)
                INSERT dbo.AiUsagePeriods (PeriodKind, PeriodStart, UsedUsd) VALUES ('D', @day, 0);
            IF NOT EXISTS (SELECT 1 FROM dbo.AiUsagePeriods WHERE PeriodKind = 'M' AND PeriodStart = @month)
                INSERT dbo.AiUsagePeriods (PeriodKind, PeriodStart, UsedUsd) VALUES ('M', @month, 0);
            UPDATE dbo.AiUsagePeriods SET UsedUsd = UsedUsd + @reservation
            WHERE (PeriodKind = 'D' AND PeriodStart = @day) OR (PeriodKind = 'M' AND PeriodStart = @month);
            COMMIT;
            SELECT 'reserved';
            """;
        var id = Guid.NewGuid();
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        command.Parameters.Add("@deployment", SqlDbType.NVarChar, 200).Value = deployment;
        command.Parameters.Add("@kind", SqlDbType.VarChar, 12).Value = kind;
        command.Parameters.Add("@inputTokens", SqlDbType.Int).Value = inputTokenEstimate;
        command.Parameters.Add("@outputTokens", SqlDbType.Int).Value = outputTokenLimit;
        command.Parameters.Add("@companyProfileId", SqlDbType.UniqueIdentifier).Value =
            companyProfileId is { } profileId ? profileId : DBNull.Value;
        string? result;
        try
        {
            result = (string?)await command.ExecuteScalarAsync(cancellationToken);
        }
        catch (SqlException exception) when (exception.Number is 208 or 50201 or 50202)
        {
            throw new AiUsageUnavailableException("The AI usage policy or deployment pricing is not configured.", exception);
        }
        return result switch
        {
            "reserved" => id,
            "rate" => throw new AiUsageLimitException("The shared AI request-rate limit has been reached. Try again shortly.", AiUsageLimitReason.Rate),
            "budget" => throw new AiUsageLimitException("The shared AI usage budget has been reached. Try again after the budget resets.", AiUsageLimitReason.Budget),
            "company" => throw new AiUsageLimitException("The company's daily opportunity-scoring limit has been reached.", AiUsageLimitReason.Company),
            _ => throw new InvalidOperationException("The AI usage reservation returned an invalid result.")
        };
    }

    public async Task CompleteAsync(Guid id, long promptTokens, long completionTokens,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DECLARE @lockResult INT;
            EXEC @lockResult = sys.sp_getapplock @Resource = N'AiUsageBudget',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @lockResult < 0 THROW 50200, 'Unable to acquire the AI usage lock.', 1;
            DECLARE @started DATETIME2, @reserved DECIMAL(19,8), @actual DECIMAL(19,8);
            SELECT @started = StartedUtc, @reserved = ReservedUsd,
                @actual = CONVERT(DECIMAL(19,8),
                    CEILING((@prompt * InputUsdPerMillion + @completion * OutputUsdPerMillion) * 100) / 100000000.0)
            FROM dbo.AiUsageRequests WHERE Id = @id AND ActualUsd IS NULL;
            IF @started IS NULL THROW 50203, 'Unable to settle the AI usage reservation.', 1;
            UPDATE request
            SET ActualUsd = @actual,
                PromptTokens = @prompt, CompletionTokens = @completion, CompletedUtc = SYSUTCDATETIME()
            FROM dbo.AiUsageRequests AS request
            WHERE request.Id = @id AND request.ActualUsd IS NULL;
            IF @@ROWCOUNT <> 1 THROW 50203, 'Unable to settle the AI usage reservation.', 1;
            UPDATE dbo.AiUsagePeriods SET UsedUsd = UsedUsd + @actual - @reserved
            WHERE (PeriodKind = 'D' AND PeriodStart = CONVERT(DATE, @started))
               OR (PeriodKind = 'M' AND PeriodStart = DATEFROMPARTS(YEAR(@started), MONTH(@started), 1));
            IF @@ROWCOUNT <> 2 THROW 50204, 'AI usage period accounting is incomplete.', 1;
            COMMIT;
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        command.Parameters.Add("@prompt", SqlDbType.BigInt).Value = promptTokens;
        command.Parameters.Add("@completion", SqlDbType.BigInt).Value = completionTokens;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

public sealed class AiUsageGuard(AiUsageStore store, ILogger<AiUsageGuard> logger) : DelegatingHandler
{
    public static readonly HttpRequestOptionsKey<Guid> ScoreCompanyProfileId = new("AiUsage.ScoreCompanyProfileId");
    private const int MaxBodyBytes = 131072;
    private const int MaxOutputTokens = 1200;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is null)
            throw new InvalidOperationException("An AI request must have a JSON body.");

        var bytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
        if (bytes.Length > MaxBodyBytes)
            throw new InvalidOperationException("The AI request exceeds the configured maximum input size.");
        var body = JsonNode.Parse(bytes) as JsonObject
            ?? throw new InvalidOperationException("The AI request body must be a JSON object.");
        var deployment = body["model"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(deployment) || deployment.Length > 200)
            throw new InvalidOperationException("The AI request must specify a configured deployment.");

        var path = request.RequestUri?.AbsolutePath;
        var kind = path?.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase) == true
            ? "chat"
            : path?.EndsWith("/embeddings", StringComparison.OrdinalIgnoreCase) == true
                ? "embedding"
                : throw new InvalidOperationException("The AI request endpoint is not supported by the usage guard.");

        var outputLimit = 0;
        if (kind == "chat")
        {
            var requested = body["max_completion_tokens"]?.GetValue<int>() ?? MaxOutputTokens;
            if (requested < 1)
                throw new InvalidOperationException("The AI output token limit must be positive.");
            outputLimit = Math.Min(requested, MaxOutputTokens);
            body.Remove("max_tokens");
            body["max_completion_tokens"] = outputLimit;
            var replacement = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(body));
            replacement.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            request.Content.Dispose();
            request.Content = replacement;
        }

        // The serialized input plus framing allowance is a conservative estimate, not a billing guarantee.
        Guid? companyProfileId = request.Options.TryGetValue(ScoreCompanyProfileId, out var profileId) ? profileId : null;
        Guid reservation;
        try
        {
            reservation = await store.ReserveAsync(
                deployment, kind, checked(bytes.Length + 8192), outputLimit, cancellationToken, companyProfileId);
        }
        catch (SqlException exception)
        {
            throw new AiUsageUnavailableException("The AI usage ledger is unavailable; requests are paused.", exception);
        }
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            await SettleAsync(reservation, 0, 0, response, cancellationToken);
            return response;
        }
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("AI request {ReservationId} failed with status {StatusCode}; its reservation remains held.",
                reservation, (int)response.StatusCode);
            return response;
        }

        var responseBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        try
        {
            using var json = JsonDocument.Parse(responseBytes);
            if (json.RootElement.TryGetProperty("usage", out var usage)
                && usage.TryGetProperty("prompt_tokens", out var prompt)
                && prompt.TryGetInt64(out var promptTokens)
                && promptTokens >= 0)
            {
                long completionTokens = 0;
                if (kind == "embedding" ||
                    (usage.TryGetProperty("completion_tokens", out var completion)
                     && completion.TryGetInt64(out completionTokens) && completionTokens >= 0))
                {
                    await SettleAsync(reservation, promptTokens, completionTokens, response, cancellationToken);
                    return response;
                }
            }
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "AI response {ReservationId} did not contain valid usage JSON.", reservation);
        }

        logger.LogWarning("AI response {ReservationId} did not report token usage; its reservation remains held.", reservation);
        return response;
    }

    private async Task SettleAsync(Guid reservation, long promptTokens, long completionTokens,
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            await store.CompleteAsync(reservation, promptTokens, completionTokens, cancellationToken);
        }
        catch (SqlException exception)
        {
            response.Dispose();
            throw new AiUsageUnavailableException("The AI usage ledger could not be updated; requests are paused.", exception);
        }
    }
}
