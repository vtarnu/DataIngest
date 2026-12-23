using System.Data;
using System.Text.Json;
using GovernmentDataAiWorker.Models.OpportunityEmbeddings;
using GovernmentDataAiWorker.Models.OpportunityProfiles;
using GovernmentDataAiWorker.Models.OpportunityScores;
using GovernmentDataAiWorker.Models.Shared;
using Microsoft.Data.SqlClient;
using OpportunityAi;

namespace GovernmentDataAiWorker.Services;

public sealed record ShortlistClaim(
    Guid CompanyProfileId, Guid OpportunityId, Guid LeaseId, byte[] OpportunityHash, byte[] CompanyHash,
    long? AnalysisRequestVersion = null);

public sealed record ShortlistWork(
    AiOpportunityRecord Opportunity, CompanyProfileOpportunityScoreInput ScoreInput,
    AiOpportunityProfile? Profile, DateTime? ProfileGeneratedUtc, bool HasEmbedding);

public sealed record ShortlistVersions(string ProfilePrompt, string ProfileModel, string ScorePrompt, string ScoreModel, string Embedding)
{
    public static ShortlistVersions FromConfiguration(IConfiguration configuration)
    {
        var model = OpportunityAiVersion.Model(configuration);
        var embedding = configuration["AzureOpenAI:EmbeddingVersion"];
        if (string.IsNullOrWhiteSpace(embedding) || embedding.Length > 50)
            throw new InvalidOperationException("Configure AzureOpenAI:EmbeddingVersion (1-50 characters).");
        return new(OpportunityAiVersion.ProfilePrompt, model, OpportunityAiVersion.ScorePrompt, model, embedding);
    }
}

public sealed class OpportunityShortlistRepository(string connectionString)
{
    // SQL Server retains the transaction isolation level on pooled connections.
    private SqlConnection CreateSerializableConnection() =>
        new(new SqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString);

    public Task ScheduleAsync(ShortlistVersions versions, CancellationToken ct, Guid? companyProfileId = null) =>
        ScheduleCoreAsync(versions, ct, companyProfileId, null);

    public Task ScheduleForAnalysisAsync(ShortlistVersions versions, CompanyAnalysisClaim claim, CancellationToken ct) =>
        ScheduleCoreAsync(versions, ct, claim.CompanyProfileId, claim);

    private async Task ScheduleCoreAsync(
        ShortlistVersions versions, CancellationToken ct, Guid? companyProfileId, CompanyAnalysisClaim? claim)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_Schedule";
        command.CommandTimeout = 120;
        AddVersions(command, versions);
        command.Parameters.Add("@CompanyProfileId", SqlDbType.UniqueIdentifier).Value =
            companyProfileId is { } id ? id : DBNull.Value;
        if (claim is not null)
        {
            command.Parameters.Add("@AnalysisRequestVersion", SqlDbType.BigInt).Value = claim.RequestVersion;
            command.Parameters.Add("@AnalysisLeaseId", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        }
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task<ShortlistClaim?> ClaimAsync(ShortlistVersions versions, CancellationToken ct, bool onDemandOnly = false)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_Claim";
        AddVersions(command, versions);
        command.Parameters.Add("@OnDemandOnly", SqlDbType.Bit).Value = onDemandOnly;
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), (byte[])reader[3], (byte[])reader[4],
                reader.IsDBNull(5) ? null : reader.GetInt64(5))
            : null;
    }

    public async Task<ShortlistWork?> GetWorkAsync(ShortlistClaim claim, ShortlistVersions versions, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_GetWork";
        AddClaim(command, claim);
        command.Parameters.Add("@profilePrompt", SqlDbType.NVarChar, 100).Value = versions.ProfilePrompt;
        command.Parameters.Add("@profileModel", SqlDbType.NVarChar, 200).Value = versions.ProfileModel;
        command.Parameters.Add("@embedding", SqlDbType.VarChar, 50).Value = versions.Embedding;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        var opportunity = new AiOpportunityRecord(
            claim.OpportunityId, Text(reader, 13), Text(reader, 14), Text(reader, 15), Text(reader, 16),
            Text(reader, 18), DateTimeValue(reader, 19), Text(reader, 20), Text(reader, 21));
        AiOpportunityProfile? profile = null;
        if (!reader.IsDBNull(22))
            profile = new(claim.OpportunityId, reader.GetString(22), reader.GetString(23), reader.GetString(24),
                reader.GetString(25), reader.GetInt32(26), reader.GetString(27));
        var profileGeneratedUtc = DateTimeValue(reader, 28);
        var scoreInput = new CompanyProfileOpportunityScoreInput(
            claim.CompanyProfileId, Text(reader, 0), Text(reader, 1), Text(reader, 2), Text(reader, 3),
            Text(reader, 4), Text(reader, 5), Text(reader, 6), Text(reader, 7), Text(reader, 8),
            reader.IsDBNull(9) ? null : reader.GetInt64(9), reader.GetDateTime(10), DateTimeValue(reader, 11),
            claim.OpportunityId, Text(reader, 12), Text(reader, 13), Text(reader, 14), Text(reader, 15),
            Text(reader, 16), DateTimeValue(reader, 17), profile?.Summary, profile?.KeywordsJson,
            profile?.RequiredCapabilitiesJson, profile?.RecommendedBusinessTypesJson, profile?.ComplexityScore,
            profile?.EstimatedContractSizeCategory, profileGeneratedUtc, DateTimeValue(reader, 19),
            Text(reader, 20), Text(reader, 21), Text(reader, 30));
        return new(opportunity, scoreInput, profile, profileGeneratedUtc, reader.GetBoolean(29));
    }

    public async Task<OpportunityWorkLock?> TryLockOpportunityAsync(Guid opportunityId, CancellationToken ct)
    {
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = "dbo.usp_AiOpportunityShortlist_Lock";
            var resource = $"AiOpportunity:{opportunityId:D}";
            command.Parameters.Add("@resource", SqlDbType.NVarChar, 255).Value = resource;
            if ((int)(await command.ExecuteScalarAsync(ct) ?? -999) < 0)
            {
                await connection.DisposeAsync();
                return null;
            }
            return new OpportunityWorkLock(connection, resource);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<bool> SaveProfileAsync(
        ShortlistClaim claim, ShortlistVersions versions, AiOpportunityProfile profile, CancellationToken ct)
    {
        await using var connection = CreateSerializableConnection();
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_SaveProfile";
        AddClaim(command, claim);
        command.Parameters.Add("@hash", SqlDbType.VarBinary, 32).Value = claim.OpportunityHash;
        command.Parameters.Add("@prompt", SqlDbType.NVarChar, 100).Value = versions.ProfilePrompt;
        command.Parameters.Add("@model", SqlDbType.NVarChar, 200).Value = versions.ProfileModel;
        command.Parameters.Add("@summary", SqlDbType.NVarChar, -1).Value = profile.Summary;
        command.Parameters.Add("@keywords", SqlDbType.NVarChar, -1).Value = profile.KeywordsJson;
        command.Parameters.Add("@capabilities", SqlDbType.NVarChar, -1).Value = profile.RequiredCapabilitiesJson;
        command.Parameters.Add("@businessTypes", SqlDbType.NVarChar, -1).Value = profile.RecommendedBusinessTypesJson;
        command.Parameters.Add("@complexity", SqlDbType.Int).Value = profile.ComplexityScore;
        command.Parameters.Add("@size", SqlDbType.NVarChar, 50).Value = profile.EstimatedContractSizeCategory;
        var saved = (bool)(await command.ExecuteScalarAsync(ct) ?? false);
        await transaction.CommitAsync(ct);
        return saved;
    }

    public async Task<bool> SaveEmbeddingAsync(
        ShortlistClaim claim, AiOpportunityEmbeddingResult embedding, CancellationToken ct)
    {
        await using var connection = CreateSerializableConnection();
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_SaveEmbedding";
        AddClaim(command, claim);
        command.Parameters.Add("@hash", SqlDbType.VarBinary, 32).Value = claim.OpportunityHash;
        command.Parameters.Add("@version", SqlDbType.VarChar, 50).Value = embedding.EmbeddingVersion;
        command.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(embedding.Vector);
        var saved = (bool)(await command.ExecuteScalarAsync(ct) ?? false);
        await transaction.CommitAsync(ct);
        return saved;
    }

    public async Task<bool> SaveScoreAsync(
        ShortlistClaim claim, ShortlistVersions versions, ShortlistWork work, AiOpportunityScoreResult result, CancellationToken ct)
    {
        await using var connection = CreateSerializableConnection();
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_SaveScore";
        AddClaim(command, claim);
        command.Parameters.Add("@profilePrompt", SqlDbType.NVarChar, 100).Value = versions.ProfilePrompt;
        command.Parameters.Add("@profileModel", SqlDbType.NVarChar, 200).Value = versions.ProfileModel;
        command.Parameters.Add("@scorePrompt", SqlDbType.NVarChar, 100).Value = versions.ScorePrompt;
        command.Parameters.Add("@scoreModel", SqlDbType.NVarChar, 200).Value = versions.ScoreModel;
        command.Parameters.Add("@opportunityHash", SqlDbType.VarBinary, 32).Value = claim.OpportunityHash;
        command.Parameters.Add("@companyHash", SqlDbType.VarBinary, 32).Value = claim.CompanyHash;
        command.Parameters.Add("@customerUpdated", SqlDbType.DateTime2).Value = work.ScoreInput.CompanyProfileUpdatedAt;
        command.Parameters.Add("@governmentGenerated", SqlDbType.DateTime2).Value =
            (object?)work.ScoreInput.GovernmentProfileGeneratedUtc ?? DBNull.Value;
        command.Parameters.Add("@profileGenerated", SqlDbType.DateTime2).Value =
            (object?)work.ProfileGeneratedUtc ?? DBNull.Value;
        command.Parameters.Add("@synced", SqlDbType.DateTime2).Value =
            (object?)work.Opportunity.LastSyncedUtc ?? DBNull.Value;
        var score = command.Parameters.Add("@score", SqlDbType.Decimal);
        score.Precision = 5;
        score.Scale = 2;
        score.Value = result.Score;
        command.Parameters.Add("@recommendation", SqlDbType.NVarChar, 50).Value = result.Recommendation;
        command.Parameters.Add("@reasoning", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(new
        {
            result.Rationale, result.MatchingCapabilities, result.SupportingEvidence, result.Risks,
            capabilitySource = !string.IsNullOrWhiteSpace(work.ScoreInput.DeclaredCapabilities)
                ? "user-provided"
                : work.ScoreInput.GovernmentSourceAwardCount is > 0 ? "government-award-evidence" : "naics-only",
            governmentEvidenceAvailable = work.ScoreInput.GovernmentSourceAwardCount is > 0,
            governmentSourceAwardCount = work.ScoreInput.GovernmentSourceAwardCount
        });
        var saved = (bool)(await command.ExecuteScalarAsync(ct) ?? false);
        await transaction.CommitAsync(ct);
        return saved;
    }

    public async Task ReleaseAsync(ShortlistClaim claim, bool deferred, bool permanent, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiOpportunityShortlist_Release";
        AddClaim(command, claim);
        command.Parameters.Add("@deferred", SqlDbType.Bit).Value = deferred;
        command.Parameters.Add("@permanent", SqlDbType.Bit).Value = permanent;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static void AddVersions(SqlCommand command, ShortlistVersions versions)
    {
        command.Parameters.Add("@ProfilePromptVersion", SqlDbType.NVarChar, 100).Value = versions.ProfilePrompt;
        command.Parameters.Add("@ProfileModelVersion", SqlDbType.NVarChar, 200).Value = versions.ProfileModel;
        command.Parameters.Add("@ScorePromptVersion", SqlDbType.NVarChar, 100).Value = versions.ScorePrompt;
        command.Parameters.Add("@ScoreModelVersion", SqlDbType.NVarChar, 200).Value = versions.ScoreModel;
    }

    private static void AddClaim(SqlCommand command, ShortlistClaim claim)
    {
        command.Parameters.Add("@company", SqlDbType.UniqueIdentifier).Value = claim.CompanyProfileId;
        command.Parameters.Add("@opportunity", SqlDbType.UniqueIdentifier).Value = claim.OpportunityId;
        command.Parameters.Add("@lease", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@analysisVersion", SqlDbType.BigInt).Value =
            claim.AnalysisRequestVersion is { } version ? version : DBNull.Value;
    }

    private static string? Text(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    private static DateTime? DateTimeValue(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
}

public sealed class OpportunityWorkLock(SqlConnection connection, string resource) : IAsyncDisposable
{
    public async ValueTask DisposeAsync()
    {
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = "dbo.usp_AiOpportunityShortlist_Unlock";
            command.Parameters.Add("@resource", SqlDbType.NVarChar, 255).Value = resource;
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            await connection.DisposeAsync();
        }
    }
}
