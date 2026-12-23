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
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractRecompete_GetFacts";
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
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractRecompete_GetState";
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
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractRecompete_Request";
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
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractRecompete_Claim";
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
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractRecompete_Complete";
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
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractRecompete_Release";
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
