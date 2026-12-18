using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.AgencyRecommendations;
using OpportunityAi;

namespace GovernmentDataAiWorker.Services;

public sealed class AgencyRecommendationRepository(string connectionString, IConfiguration configuration)
{
    public async Task<IReadOnlyList<AiAgencyRecommendationInput>> GetPendingAsync(
        Guid? afterCompanyId,
        string? afterAgencyName,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIAgencyRecommendation_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterCompanyId", SqlDbType.UniqueIdentifier)
        {
            Value = afterCompanyId is { } companyId ? companyId : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@AfterAgencyName", SqlDbType.NVarChar, 500)
        {
            Value = (object?)afterAgencyName ?? DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });
        var promptVersion = OpportunityAiVersion.AgencyRecommendationPrompt;
        var modelVersion = OpportunityAiVersion.ProfileModel(configuration);
        command.Parameters.Add(new SqlParameter("@PromptVersion", SqlDbType.NVarChar, 100) { Value = promptVersion });
        command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200) { Value = modelVersion });

        return await ReadPendingAsync(command, promptVersion, modelVersion, cancellationToken);
    }

    public async Task<IReadOnlyList<AiAgencyRecommendationInput>> GetPendingForCompanyAsync(
        Guid companyProfileId, CancellationToken cancellationToken, long? requestVersion = null)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiCompanyAnalysis_AgencyPending";
        command.CommandTimeout = 60;
        var promptVersion = OpportunityAiVersion.AgencyRecommendationPrompt;
        var modelVersion = OpportunityAiVersion.ProfileModel(configuration);
        command.Parameters.Add("@CompanyProfileId", SqlDbType.UniqueIdentifier).Value = companyProfileId;
        command.Parameters.Add("@CompanyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
        command.Parameters.Add("@CompanyModelVersion", SqlDbType.NVarChar, 200).Value = modelVersion;
        command.Parameters.Add("@PromptVersion", SqlDbType.NVarChar, 100).Value = promptVersion;
        command.Parameters.Add("@ModelVersion", SqlDbType.NVarChar, 200).Value = modelVersion;
        command.Parameters.Add("@RequestVersion", SqlDbType.BigInt).Value =
            requestVersion is { } version ? version : DBNull.Value;
        return await ReadPendingAsync(command, promptVersion, modelVersion, cancellationToken);
    }

    private static async Task<IReadOnlyList<AiAgencyRecommendationInput>> ReadPendingAsync(
        SqlCommand command, string promptVersion, string modelVersion, CancellationToken cancellationToken)
    {
        var recommendations = new List<AiAgencyRecommendationInput>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            recommendations.Add(new AiAgencyRecommendationInput(
                reader.GetGuid(0),
                reader.GetString(1),
                ReadString(reader, 2),
                ReadString(reader, 3),
                ReadString(reader, 4),
                ReadString(reader, 5),
                ReadString(reader, 6),
                reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                reader.IsDBNull(9) ? null : reader.GetDateTime(9),
                reader.GetFieldValue<byte[]>(10), promptVersion, modelVersion));
        }

        return recommendations;
    }

    public async Task SaveAsync(
        AiAgencyRecommendation recommendation, CancellationToken cancellationToken, CompanyAnalysisClaim? claim = null)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIAgencyRecommendation_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@Id", SqlDbType.UniqueIdentifier) { Value = recommendation.Id });
        command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = recommendation.CompanyId });
        command.Parameters.Add(new SqlParameter("@AgencyName", SqlDbType.NVarChar, 500) { Value = recommendation.AgencyName });
        command.Parameters.Add(new SqlParameter("@RecommendationScore", SqlDbType.Int) { Value = recommendation.RecommendationScore });
        command.Parameters.Add(new SqlParameter("@RationaleJson", SqlDbType.NVarChar, -1) { Value = recommendation.RationaleJson });
        command.Parameters.Add(new SqlParameter("@CompanyProfileGeneratedUtc", SqlDbType.DateTime2)
        {
            Value = recommendation.CompanyProfileGeneratedUtc is { } profileUtc ? profileUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@SourceLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = recommendation.SourceLastSyncedUtc is { } sourceUtc ? sourceUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@SourceInputHash", SqlDbType.VarBinary, 32) { Value = recommendation.SourceInputHash });
        command.Parameters.Add(new SqlParameter("@PromptVersion", SqlDbType.NVarChar, 100) { Value = recommendation.PromptVersion });
        command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200) { Value = recommendation.ModelVersion });
        if (claim is not null)
        {
            command.Parameters.Add("@CompanyProfileId", SqlDbType.UniqueIdentifier).Value = claim.CompanyProfileId;
            command.Parameters.Add("@RequestVersion", SqlDbType.BigInt).Value = claim.RequestVersion;
            command.Parameters.Add("@LeaseId", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
            command.Parameters.Add("@CompanyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
            command.Parameters.Add("@CompanyModelVersion", SqlDbType.NVarChar, 200).Value = OpportunityAiVersion.ProfileModel(configuration);
        }
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string? ReadString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
