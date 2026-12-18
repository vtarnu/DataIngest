using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.CompanyProfiles;
using OpportunityAi;

namespace GovernmentDataAiWorker.Services;

public sealed class CompanyProfileRepository(string connectionString, IConfiguration configuration)
{
    public async Task<IReadOnlyList<AiCompanyProfileInput>> GetPendingAsync(
        string? afterCompanyUei,
        int batchSize,
        CancellationToken cancellationToken,
        Guid? companyProfileId = null)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AICompanyProfile_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterCompanyUEI", SqlDbType.NVarChar, 100)
        {
            Value = (object?)afterCompanyUei ?? DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier)
        {
            Value = companyProfileId is { } id ? id : DBNull.Value
        });
        var promptVersion = OpportunityAiVersion.CompanyProfilePrompt;
        var modelVersion = OpportunityAiVersion.ProfileModel(configuration);
        command.Parameters.Add(new SqlParameter("@PromptVersion", SqlDbType.NVarChar, 100) { Value = promptVersion });
        command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200) { Value = modelVersion });

        var companies = new List<AiCompanyProfileInput>(batchSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            companies.Add(new AiCompanyProfileInput(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt64(3),
                reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                reader.GetFieldValue<byte[]>(5), promptVersion, modelVersion));
        }

        return companies;
    }

    public async Task SaveAsync(
        AiCompanyProfile profile, CancellationToken cancellationToken, CompanyAnalysisClaim? claim = null)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AICompanyProfile_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@CompanyUEI", SqlDbType.NVarChar, 100) { Value = profile.CompanyUei });
        command.Parameters.Add(new SqlParameter("@CompanyName", SqlDbType.NVarChar, 1000) { Value = profile.CompanyName });
        command.Parameters.Add(new SqlParameter("@SourceAwardCount", SqlDbType.BigInt) { Value = profile.SourceAwardCount });
        command.Parameters.Add(new SqlParameter("@SourceLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = profile.SourceLastSyncedUtc is { } sourceUtc ? sourceUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@ExecutiveSummary", SqlDbType.NVarChar, -1) { Value = profile.ExecutiveSummary });
        command.Parameters.Add(new SqlParameter("@CoreCapabilitiesJson", SqlDbType.NVarChar, -1) { Value = profile.CoreCapabilitiesJson });
        command.Parameters.Add(new SqlParameter("@IndustryKeywordsJson", SqlDbType.NVarChar, -1) { Value = profile.IndustryKeywordsJson });
        command.Parameters.Add(new SqlParameter("@PreferredAgenciesJson", SqlDbType.NVarChar, -1) { Value = profile.PreferredAgenciesJson });
        command.Parameters.Add(new SqlParameter("@PreferredNAICSJson", SqlDbType.NVarChar, -1) { Value = profile.PreferredNaicsJson });
        command.Parameters.Add(new SqlParameter("@SourceEvidenceHash", SqlDbType.VarBinary, 32) { Value = profile.SourceEvidenceHash });
        command.Parameters.Add(new SqlParameter("@PromptVersion", SqlDbType.NVarChar, 100) { Value = profile.PromptVersion });
        command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200) { Value = profile.ModelVersion });
        if (claim is not null)
        {
            command.Parameters.Add("@CompanyProfileId", SqlDbType.UniqueIdentifier).Value = claim.CompanyProfileId;
            command.Parameters.Add("@RequestVersion", SqlDbType.BigInt).Value = claim.RequestVersion;
            command.Parameters.Add("@LeaseId", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        }
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
