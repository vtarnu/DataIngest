using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;

namespace ContractRecompetes;

public sealed record RecompeteFacts(
    Guid Id, string ContractId, string? Piid, string? ReferencedIdvPiid, string? AwardType,
    string? ContractType, string? SolicitationId, string? VendorName, string? AwardeeName,
    string? AwardingAgency, decimal? AwardAmount, decimal? PotentialValue, decimal? BaseAndAllOptionsValue,
    DateOnly? DateSigned, DateOnly? EffectiveDate, DateOnly? CurrentCompletionDate,
    DateOnly? UltimateCompletionDate, string? NaicsCode, string? SetAsideType, DateTime? LastSyncedUtc,
    byte[] SourceHash);

/// <summary>State and, when ready, an AI-generated estimate for a SAM contract award.</summary>
public sealed record RecompeteState(
    string Status, DateOnly? EstimatedRecompeteDate, decimal? ConfidenceScore,
    DateOnly? RecommendedPreparationDate, DateTimeOffset? GeneratedUtc);

public sealed record RecompeteClaim(Guid AwardId, Guid LeaseId, byte[] SourceHash);
public sealed record RecompeteResult(DateOnly? EstimatedDate, decimal Confidence, DateOnly? PreparationDate);

public static class RecompeteVersion
{
    public const string Prompt = "contract-recompete-v1";

    public static string Model(IConfiguration configuration)
    {
        var value = configuration["ContractRecompetes:ModelVersion"] ?? configuration["AzureOpenAI:DeploymentName"];
        return !string.IsNullOrWhiteSpace(value) && value.Length <= 200
            ? value
            : throw new InvalidOperationException("Configure the contract recompete model version (1-200 characters).");
    }
}

public sealed class ContractRecompeteQueue(string connectionString)
{
    public async Task<RecompeteFacts?> GetFactsAsync(Guid awardId, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        return await GetFactsAsync(connection, null, awardId, ct);
    }

    private static async Task<RecompeteFacts?> GetFactsAsync(
        SqlConnection connection, SqlTransaction? transaction, Guid awardId, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT a.Id, a.ContractId, a.Piid, a.ReferencedIdvPiid, a.AwardType, a.ContractType,
                a.SolicitationId, a.VendorName, a.AwardeeName, a.AwardingAgency, a.AwardAmount,
                a.PotentialValue, a.BaseAndAllOptionsValue, a.DateSigned, a.EffectiveDate,
                a.CurrentCompletionDate, a.UltimateCompletionDate, a.NaicsCode, a.SetAsideType,
                a.LastSyncedUtc, HASHBYTES('SHA2_256', source.Snapshot)
            FROM dbo.ContractAwards AS a WITH (HOLDLOCK)
            CROSS APPLY
            (
                SELECT a.ContractId, a.Piid, a.ReferencedIdvPiid, a.AwardType, a.ContractType,
                    a.SolicitationId, a.VendorName, a.AwardeeName, a.AwardingAgency, a.AwardAmount,
                    a.PotentialValue, a.BaseAndAllOptionsValue, a.DateSigned, a.EffectiveDate,
                    a.CurrentCompletionDate, a.UltimateCompletionDate, a.NaicsCode, a.SetAsideType
                FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES
            ) AS source(Snapshot)
            WHERE a.Id = @id;
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = awardId;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new RecompeteFacts(
            reader.GetGuid(0), reader.GetString(1), Text(reader, 2), Text(reader, 3), Text(reader, 4),
            Text(reader, 5), Text(reader, 6), Text(reader, 7), Text(reader, 8), Text(reader, 9),
            Number(reader, 10), Number(reader, 11), Number(reader, 12), Date(reader, 13), Date(reader, 14),
            Date(reader, 15), Date(reader, 16), Text(reader, 17), Text(reader, 18),
            reader.IsDBNull(19) ? null : reader.GetDateTime(19), (byte[])reader[20]);
    }

    public async Task<RecompeteState?> GetStateAsync(Guid awardId, string model, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var facts = await GetFactsAsync(connection, transaction, awardId, ct);
        if (facts is null) return null;
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT request.Status, request.SourceHash, request.PromptVersion, request.ModelVersion,
                result.EstimatedRecompeteDate, result.ConfidenceScore, result.RecommendedPreparationDate, result.GeneratedUtc
            FROM dbo.AiContractRecompeteRequests AS request WITH (HOLDLOCK)
            LEFT JOIN dbo.AIContractRecompetes AS result ON result.ContractAwardId = request.ContractAwardId
            WHERE request.ContractAwardId = @id;
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = awardId;
        RecompeteState state;
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            if (!await reader.ReadAsync(ct))
                state = new("not_requested", null, null, null, null);
            else if (!CryptographicOperations.FixedTimeEquals((byte[])reader[1], facts.SourceHash)
                || Text(reader, 2) != RecompeteVersion.Prompt || Text(reader, 3) != model)
                state = new("stale", null, null, null, null);
            else
            {
                var status = reader.GetString(0);
                if (status == "ready" && (reader.IsDBNull(5) || reader.IsDBNull(7)))
                    throw new InvalidOperationException("The ready recompete request has no saved analysis.");
                state = status == "ready"
                    ? new(status, Date(reader, 4), Number(reader, 5), Date(reader, 6),
                        reader.IsDBNull(7) ? null : new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc)))
                    : new(status, null, null, null, null);
            }
        }
        await transaction.CommitAsync(ct);
        return state;
    }

    public async Task<bool> RequestAsync(Guid awardId, string model, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var facts = await GetFactsAsync(connection, transaction, awardId, ct);
        if (facts is null) return false;
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            IF EXISTS (SELECT 1 FROM dbo.AiContractRecompeteRequests WITH (UPDLOCK, HOLDLOCK) WHERE ContractAwardId = @id)
                UPDATE dbo.AiContractRecompeteRequests
                SET Status = 'queued', SourceHash = @hash, PromptVersion = @prompt, ModelVersion = @model,
                    RequestedUtc = SYSUTCDATETIME(), LeaseId = NULL, LeaseUntilUtc = NULL, Attempts = 0
                WHERE ContractAwardId = @id
                  AND (Status = 'failed' OR SourceHash <> @hash OR PromptVersion <> @prompt OR ModelVersion <> @model);
            ELSE
                INSERT dbo.AiContractRecompeteRequests
                    (ContractAwardId, Status, SourceHash, PromptVersion, ModelVersion, RequestedUtc, Attempts)
                VALUES (@id, 'queued', @hash, @prompt, @model, SYSUTCDATETIME(), 0);
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = awardId;
        command.Parameters.Add("@hash", SqlDbType.VarBinary, 32).Value = facts.SourceHash;
        command.Parameters.Add("@prompt", SqlDbType.NVarChar, 100).Value = RecompeteVersion.Prompt;
        command.Parameters.Add("@model", SqlDbType.NVarChar, 200).Value = model;
        await command.ExecuteNonQueryAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<RecompeteClaim?> ClaimAsync(string model, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.AiContractRecompeteRequests SET Status = 'failed', LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE Status = 'processing' AND LeaseUntilUtc < SYSUTCDATETIME() AND Attempts >= 3;
            ;WITH candidate AS
            (
                SELECT TOP (1) * FROM dbo.AiContractRecompeteRequests WITH (UPDLOCK, READPAST, READCOMMITTEDLOCK)
                WHERE ModelVersion = @model AND PromptVersion = @prompt AND Attempts < 3
                  AND (Status = 'queued' OR (Status = 'processing' AND LeaseUntilUtc < SYSUTCDATETIME()))
                ORDER BY RequestedUtc
            )
            UPDATE candidate SET Status = 'processing', LeaseId = NEWID(),
                LeaseUntilUtc = DATEADD(MINUTE, 5, SYSUTCDATETIME()), Attempts = Attempts + 1
            OUTPUT inserted.ContractAwardId, inserted.LeaseId, inserted.SourceHash;
            """;
        command.Parameters.Add("@prompt", SqlDbType.NVarChar, 100).Value = RecompeteVersion.Prompt;
        command.Parameters.Add("@model", SqlDbType.NVarChar, 200).Value = model;
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new(reader.GetGuid(0), reader.GetGuid(1), (byte[])reader[2]) : null;
    }

    public async Task<bool> CompleteAsync(RecompeteClaim claim, RecompeteResult result, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var facts = await GetFactsAsync(connection, transaction, claim.AwardId, ct);
        var fresh = facts is not null && CryptographicOperations.FixedTimeEquals(facts.SourceHash, claim.SourceHash);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE dbo.AiContractRecompeteRequests
            SET Status = CASE WHEN @fresh = 1 THEN 'ready' ELSE 'failed' END, LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE ContractAwardId = @id AND Status = 'processing'
              AND LeaseId = @lease AND LeaseUntilUtc > SYSUTCDATETIME();
            IF @@ROWCOUNT = 1 AND @fresh = 1
            BEGIN
                UPDATE dbo.AIContractRecompetes WITH (UPDLOCK, HOLDLOCK)
                SET IncumbentVendor = @vendor, EstimatedRecompeteDate = @estimated, ConfidenceScore = @confidence,
                    RecommendedPreparationDate = @preparation, SourceLastSyncedUtc = @synced, GeneratedUtc = SYSUTCDATETIME()
                WHERE ContractAwardId = @id;
                IF @@ROWCOUNT = 0
                    INSERT dbo.AIContractRecompetes
                        (Id, ContractAwardId, IncumbentVendor, EstimatedRecompeteDate, ConfidenceScore,
                         RecommendedPreparationDate, SourceLastSyncedUtc, GeneratedUtc)
                    VALUES (NEWID(), @id, @vendor, @estimated, @confidence, @preparation, @synced, SYSUTCDATETIME());
                SELECT CAST(1 AS BIT);
            END
            ELSE SELECT CAST(0 AS BIT);
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = claim.AwardId;
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@fresh", SqlDbType.Bit).Value = fresh;
        command.Parameters.Add("@vendor", SqlDbType.NVarChar, 1000).Value =
            (object?)(facts?.VendorName ?? facts?.AwardeeName) ?? DBNull.Value;
        command.Parameters.Add("@estimated", SqlDbType.Date).Value =
            result.EstimatedDate is { } estimated ? estimated.ToDateTime(TimeOnly.MinValue) : DBNull.Value;
        command.Parameters.Add("@preparation", SqlDbType.Date).Value =
            result.PreparationDate is { } preparation ? preparation.ToDateTime(TimeOnly.MinValue) : DBNull.Value;
        var confidence = command.Parameters.Add("@confidence", SqlDbType.Decimal);
        confidence.Precision = 5;
        confidence.Scale = 2;
        confidence.Value = result.Confidence;
        command.Parameters.Add("@synced", SqlDbType.DateTime2).Value = (object?)facts?.LastSyncedUtc ?? DBNull.Value;
        var saved = (bool)(await command.ExecuteScalarAsync(ct) ?? false);
        await transaction.CommitAsync(ct);
        return saved;
    }

    public async Task ReleaseAsync(RecompeteClaim claim, bool deferred, bool permanent, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.AiContractRecompeteRequests
            SET Status = CASE WHEN @deferred = 1 THEN 'queued'
                              WHEN @permanent = 1 OR Attempts >= 3 THEN 'failed' ELSE 'queued' END,
                Attempts = CASE WHEN @deferred = 1 AND Attempts > 0 THEN Attempts - 1 ELSE Attempts END,
                LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE ContractAwardId = @id AND Status = 'processing' AND LeaseId = @lease;
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = claim.AwardId;
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@deferred", SqlDbType.Bit).Value = deferred;
        command.Parameters.Add("@permanent", SqlDbType.Bit).Value = permanent;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static string? Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    private static decimal? Number(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    private static DateOnly? Date(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : DateOnly.FromDateTime(reader.GetDateTime(ordinal));
}
