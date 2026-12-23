using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;

namespace ContractSummaries;

public sealed record AwardSearchResult(string Source, Guid Id, string AwardNumber, string? RecordKey, string? Agency, string? Vendor);

public sealed class ContractSummaryRepository(string connectionString)
{
    public async Task<IReadOnlyList<AwardSearchResult>> SearchAsync(string source, string prefix, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = source == "sam" ? "dbo.usp_ContractSummary_SearchSam" : "dbo.usp_ContractSummary_SearchSpending";
        var escaped = prefix.Replace("~", "~~").Replace("%", "~%").Replace("_", "~_").Replace("[", "~[");
        command.Parameters.Add("@prefix", SqlDbType.NVarChar, 610).Value = escaped + "%";
        var results = new List<AwardSearchResult>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            results.Add(new(source, reader.GetGuid(0), reader.GetString(1), Text(reader, 2), Text(reader, 3), Text(reader, 4)));
        return results;
    }

    public async Task<AwardFacts?> GetAwardAsync(string source, Guid id, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        return await GetAwardAsync(connection, null, source, id, ct);
    }

    private static async Task<AwardFacts?> GetAwardAsync(
        SqlConnection connection, SqlTransaction? transaction, string source, Guid id, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = source == "sam" ? "dbo.usp_ContractSummary_GetSamAward" : "dbo.usp_ContractSummary_GetSpendingAward";
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new AwardFacts(source, reader.GetGuid(0), reader.GetString(1), Text(reader, 2), Text(reader, 3), Text(reader, 4),
            Text(reader, 5), Text(reader, 6), Number(reader, 7), Number(reader, 8),
            Date(reader, 9), Date(reader, 10), Date(reader, 11), Text(reader, 12),
            Text(reader, 13), Text(reader, 14), Text(reader, 15), Text(reader, 16));
    }

    public async Task<(AwardFacts Facts, SummaryState State)?> GetCurrentAsync(
        string source, Guid id, string model, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var facts = await GetAwardAsync(connection, transaction, source, id, ct);
        if (facts is null)
        {
            await transaction.CommitAsync(ct);
            return null;
        }
        var state = await GetStateAsync(connection, transaction, facts, model, ct);
        await transaction.CommitAsync(ct);
        return (facts, state);
    }

    private static async Task<SummaryState> GetStateAsync(
        SqlConnection connection, SqlTransaction? transaction, AwardFacts facts, string model, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractSummary_GetState";
        AddKey(command, facts.Source, facts.Id);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return new("not_requested", null, null, null);
        if (reader.IsDBNull(1) || !CryptographicOperations.FixedTimeEquals((byte[])reader[1], ContractSummaryVersion.Hash(facts))
            || Text(reader, 2) != ContractSummaryVersion.Prompt || Text(reader, 3) != model)
            return new("stale", null, null, null);
        var status = reader.GetString(0);
        return new(status, status == "ready" ? Text(reader, 4) : null,
            status == "ready" && !reader.IsDBNull(5)
                ? new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc)) : null,
            Text(reader, 3));
    }

    public async Task<bool> RequestAsync(AwardFacts facts, string model, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var current = await GetAwardAsync(connection, transaction, facts.Source, facts.Id, ct);
        var hash = ContractSummaryVersion.Hash(facts);
        if (current is null || !CryptographicOperations.FixedTimeEquals(hash, ContractSummaryVersion.Hash(current)))
        {
            await transaction.RollbackAsync(ct);
            return false;
        }

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractSummary_Request";
        AddKey(command, facts.Source, facts.Id);
        command.Parameters.Add("@hash", SqlDbType.VarBinary, 32).Value = hash;
        command.Parameters.Add("@prompt", SqlDbType.NVarChar, 100).Value = ContractSummaryVersion.Prompt;
        command.Parameters.Add("@model", SqlDbType.NVarChar, 200).Value = model;
        await command.ExecuteNonQueryAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<SummaryClaim?> ClaimAsync(string model, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractSummary_Claim";
        command.Parameters.Add("@prompt", SqlDbType.NVarChar, 100).Value = ContractSummaryVersion.Prompt;
        command.Parameters.Add("@model", SqlDbType.NVarChar, 200).Value = model;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new(reader.GetString(0), reader.GetGuid(1), reader.GetGuid(2), (byte[])reader[3]);
    }

    public async Task<bool> CompleteAsync(SummaryClaim claim, string summary, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var current = await GetAwardAsync(connection, transaction, claim.Source, claim.AwardId, ct);
        var fresh = current is not null && CryptographicOperations.FixedTimeEquals(
            claim.SourceHash, ContractSummaryVersion.Hash(current));
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractSummary_Complete";
        AddKey(command, claim.Source, claim.AwardId);
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@status", SqlDbType.VarChar, 12).Value = fresh ? "ready" : "failed";
        command.Parameters.Add("@summary", SqlDbType.NVarChar, -1).Value = fresh ? summary : DBNull.Value;
        var updated = await command.ExecuteNonQueryAsync(ct);
        await transaction.CommitAsync(ct);
        return fresh && updated == 1;
    }

    public async Task DeferAsync(SummaryClaim claim, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractSummary_Defer";
        AddKey(command, claim.Source, claim.AwardId);
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task FailAsync(SummaryClaim claim, bool permanent, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_ContractSummary_Fail";
        AddKey(command, claim.Source, claim.AwardId);
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@permanent", SqlDbType.Bit).Value = permanent;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static void AddKey(SqlCommand command, string source, Guid id)
    {
        command.Parameters.Add("@source", SqlDbType.VarChar, 12).Value = source;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
    }

    private static string? Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    private static decimal? Number(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    private static DateOnly? Date(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : DateOnly.FromDateTime(reader.GetDateTime(ordinal));
}
