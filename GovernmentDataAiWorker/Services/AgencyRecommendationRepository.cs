using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.AgencyRecommendations;

namespace GovernmentDataAiWorker.Services;

public sealed class AgencyRecommendationRepository(string connectionString)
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

        var recommendations = new List<AiAgencyRecommendationInput>(batchSize);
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
                reader.IsDBNull(9) ? null : reader.GetDateTime(9)));
        }

        return recommendations;
    }

    public async Task SaveAsync(AiAgencyRecommendation recommendation, CancellationToken cancellationToken)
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
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string? ReadString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
