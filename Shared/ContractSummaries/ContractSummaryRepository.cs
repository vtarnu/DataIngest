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
        command.CommandText = source == "sam"
            ? """
              SELECT TOP (20) Id, Piid, ContractId, AwardingAgency, COALESCE(VendorName, AwardeeName)
              FROM dbo.ContractAwards WHERE Piid LIKE @prefix ESCAPE N'~' ORDER BY Piid, ContractId
              """
            : """
              SELECT TOP (20) Id, AwardId, CAST(NULL AS NVARCHAR(300)), AwardingAgency, RecipientName
              FROM dbo.SpendingAwards WHERE AwardId LIKE @prefix ESCAPE N'~' ORDER BY AwardId
              """;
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
        command.CommandText = source == "sam"
            ? """
              SELECT a.Id, COALESCE(a.Piid, a.ContractId), a.ContractId, CAST(NULL AS NVARCHAR(200)),
                     LEFT(COALESCE(details.DetailedDescription, details.CoreDescription), 4000),
                     a.AwardingAgency, COALESCE(a.VendorName, a.AwardeeName), a.AwardAmount, a.PotentialValue,
                     a.DateSigned, a.EffectiveDate, a.CurrentCompletionDate, a.NaicsCode,
                     COALESCE(details.DetailedPsc, details.CorePsc, a.PscCode),
                     COALESCE(details.DetailedCompetition, details.CoreCompetition, a.ExtentCompeted),
                     COALESCE(details.DetailedSetAside, details.CoreSetAside, a.SetAsideType),
                     COALESCE(details.DetailedProduct, details.CoreProduct, a.ProductOrServiceName)
              FROM dbo.ContractAwards a WITH (HOLDLOCK)
              OUTER APPLY (SELECT TOP (1) r.JsonPayload FROM dbo.ContractAwardsRaw r WITH (HOLDLOCK)
                           WHERE r.ContractId = a.ContractId ORDER BY r.ImportedUtc DESC, r.Id DESC) latest
              OUTER APPLY OPENJSON(latest.JsonPayload) WITH (
                  DetailedDescription NVARCHAR(MAX) '$.awardDetails.productOrServiceInformation.descriptionOfContractRequirement',
                  CoreDescription NVARCHAR(MAX) '$.coreData.productOrServiceInformation.descriptionOfContractRequirement',
                  DetailedPsc NVARCHAR(20) '$.awardDetails.productOrServiceInformation.productOrService.code',
                  CorePsc NVARCHAR(20) '$.coreData.productOrServiceInformation.productOrService.code',
                  DetailedProduct NVARCHAR(500) '$.awardDetails.productOrServiceInformation.productOrService.name',
                  CoreProduct NVARCHAR(500) '$.coreData.productOrServiceInformation.productOrService.name',
                  DetailedCompetition NVARCHAR(200) '$.awardDetails.competitionInformation.extentCompeted.name',
                  CoreCompetition NVARCHAR(200) '$.coreData.competitionInformation.extentCompeted.name',
                  DetailedSetAside NVARCHAR(200) '$.awardDetails.competitionInformation.typeOfSetAside.name',
                  CoreSetAside NVARCHAR(200) '$.coreData.competitionInformation.typeOfSetAside.name'
              ) details
              WHERE a.Id = @id
              """
            : """
              SELECT s.Id, s.AwardId, CAST(NULL AS NVARCHAR(300)),
                     CASE WHEN raw.IdCount > 1 OR (raw.GeneratedId IS NOT NULL AND s.GeneratedAwardId IS NOT NULL
                                AND raw.GeneratedId <> s.GeneratedAwardId)
                          THEN NULL ELSE COALESCE(raw.GeneratedId, s.GeneratedAwardId) END,
                     LEFT(CASE WHEN latest.Id IS NOT NULL THEN details.Description
                               ELSE COALESCE(s.ContractDescription, s.AwardDescription) END, 4000),
                     s.AwardingAgency, s.RecipientName, s.AwardAmount, s.PotentialAwardAmount,
                     s.SignedDate, s.StartDate, s.EndDate, s.NaicsCode, s.PscCode,
                     CAST(NULL AS NVARCHAR(200)), CAST(NULL AS NVARCHAR(200)), CAST(NULL AS NVARCHAR(500))
              FROM dbo.SpendingAwards s WITH (HOLDLOCK)
              OUTER APPLY (SELECT COUNT(DISTINCT r.GeneratedAwardId) AS IdCount, MAX(r.GeneratedAwardId) AS GeneratedId
                           FROM dbo.SpendingAwardsRaw r WITH (HOLDLOCK) WHERE r.AwardId = s.AwardId) raw
              OUTER APPLY (SELECT TOP (1) r.Id, r.JsonPayload FROM dbo.SpendingAwardsRaw r WITH (HOLDLOCK)
                           WHERE r.AwardId = s.AwardId ORDER BY r.ImportedUtc DESC, r.Id DESC) latest
              OUTER APPLY OPENJSON(latest.JsonPayload) WITH (Description NVARCHAR(MAX) '$.Description') details
              WHERE s.Id = @id AND s.AwardId IS NOT NULL
              """;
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
        command.CommandText = """
            SELECT Status, SourceHash, PromptVersion, ModelVersion, Summary, GeneratedUtc
            FROM dbo.ContractSummaries WITH (HOLDLOCK) WHERE Source = @source AND AwardId = @id
            """;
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
        command.CommandText = """
            IF EXISTS (SELECT 1 FROM dbo.ContractSummaries WITH (UPDLOCK, HOLDLOCK)
                       WHERE Source = @source AND AwardId = @id)
            BEGIN
                UPDATE dbo.ContractSummaries SET Status = 'queued', SourceHash = @hash,
                    PromptVersion = @prompt, ModelVersion = @model, Summary = NULL, GeneratedUtc = NULL,
                    RequestedUtc = SYSUTCDATETIME(), LeaseId = NULL, LeaseUntilUtc = NULL, Attempts = 0
                WHERE Source = @source AND AwardId = @id
                  AND (Status = 'failed' OR SourceHash <> @hash OR SourceHash IS NULL
                       OR PromptVersion <> @prompt OR PromptVersion IS NULL
                       OR ModelVersion <> @model OR ModelVersion IS NULL);
            END
            ELSE
                INSERT dbo.ContractSummaries (Source, AwardId, Status, SourceHash, PromptVersion, ModelVersion, RequestedUtc, Attempts)
                VALUES (@source, @id, 'queued', @hash, @prompt, @model, SYSUTCDATETIME(), 0);
            """;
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
        command.CommandText = """
            SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
            UPDATE dbo.ContractSummaries SET Status = 'failed', LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE Status = 'processing' AND LeaseUntilUtc < SYSUTCDATETIME() AND Attempts >= 3;
            ;WITH candidate AS
            (
                SELECT TOP (1) * FROM dbo.ContractSummaries WITH (UPDLOCK, READPAST, READCOMMITTEDLOCK)
                WHERE ModelVersion = @model AND PromptVersion = @prompt AND Attempts < 3
                  AND (Status = 'queued' OR (Status = 'processing' AND LeaseUntilUtc < SYSUTCDATETIME()))
                ORDER BY RequestedUtc
            )
            UPDATE candidate SET Status = 'processing', LeaseId = NEWID(),
                LeaseUntilUtc = DATEADD(minute, 5, SYSUTCDATETIME()), Attempts = Attempts + 1
            OUTPUT inserted.Source, inserted.AwardId, inserted.LeaseId, inserted.SourceHash;
            """;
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
        command.CommandText = """
            UPDATE dbo.ContractSummaries SET Status = @status, Summary = @summary,
                GeneratedUtc = CASE WHEN @status = 'ready' THEN SYSUTCDATETIME() ELSE NULL END,
                LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE Source = @source AND AwardId = @id AND Status = 'processing'
              AND LeaseId = @lease AND LeaseUntilUtc > SYSUTCDATETIME();
            """;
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
        command.CommandText = """
            UPDATE dbo.ContractSummaries SET Status = 'queued',
                Attempts = CASE WHEN Attempts > 0 THEN Attempts - 1 ELSE 0 END,
                LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE Source = @source AND AwardId = @id AND Status = 'processing' AND LeaseId = @lease;
            """;
        AddKey(command, claim.Source, claim.AwardId);
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task FailAsync(SummaryClaim claim, bool permanent, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE dbo.ContractSummaries SET Status = CASE WHEN @permanent = 1 OR Attempts >= 3 THEN 'failed' ELSE 'queued' END,
                LeaseId = NULL, LeaseUntilUtc = NULL
            WHERE Source = @source AND AwardId = @id AND Status = 'processing' AND LeaseId = @lease;
            """;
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
