using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.OpportunityScores;

namespace GovernmentDataAiWorker.Services;

public sealed class OpportunityScoreRepository(string connectionString)
{
    public async Task<IReadOnlyList<AiOpportunityScoreInput>> GetPendingAsync(
        Guid? afterCompanyId,
        Guid? afterOpportunityId,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIOpportunityScore_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterCompanyId", SqlDbType.UniqueIdentifier)
        {
            Value = afterCompanyId is { } companyId ? companyId : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@AfterOpportunityId", SqlDbType.UniqueIdentifier)
        {
            Value = afterOpportunityId is { } opportunityId ? opportunityId : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });

        var scores = new List<AiOpportunityScoreInput>(batchSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            scores.Add(new AiOpportunityScoreInput(
                reader.GetGuid(0),
                ReadString(reader, 1),
                ReadString(reader, 2),
                ReadString(reader, 3),
                ReadString(reader, 4),
                ReadString(reader, 5),
                ReadString(reader, 6),
                reader.GetGuid(7),
                ReadString(reader, 8),
                ReadString(reader, 9),
                ReadString(reader, 10),
                ReadString(reader, 11),
                ReadString(reader, 12),
                reader.IsDBNull(13) ? null : reader.GetDateTime(13),
                ReadString(reader, 14),
                ReadString(reader, 15),
                ReadString(reader, 16),
                ReadString(reader, 17),
                reader.IsDBNull(18) ? null : reader.GetInt32(18),
                ReadString(reader, 19),
                reader.IsDBNull(20) ? null : reader.GetDateTime(20),
                reader.IsDBNull(21) ? null : reader.GetDateTime(21),
                reader.IsDBNull(22) ? null : reader.GetDateTime(22)));
        }

        return scores;
    }

    public async Task SaveAsync(AiOpportunityScore score, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIOpportunityScore_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@Id", SqlDbType.UniqueIdentifier) { Value = score.Id });
        command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = score.CompanyId });
        command.Parameters.Add(new SqlParameter("@OpportunityId", SqlDbType.UniqueIdentifier) { Value = score.OpportunityId });
        command.Parameters.Add(new SqlParameter("@Score", SqlDbType.Decimal)
        {
            Precision = 5,
            Scale = 2,
            Value = score.Score
        });
        command.Parameters.Add(new SqlParameter("@Recommendation", SqlDbType.NVarChar, 50) { Value = score.Recommendation });
        command.Parameters.Add(new SqlParameter("@ReasoningJson", SqlDbType.NVarChar, -1) { Value = score.ReasoningJson });
        command.Parameters.Add(new SqlParameter("@CompanyProfileGeneratedUtc", SqlDbType.DateTime2)
        {
            Value = score.CompanyProfileGeneratedUtc is { } companyUtc ? companyUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@OpportunityProfileGeneratedUtc", SqlDbType.DateTime2)
        {
            Value = score.OpportunityProfileGeneratedUtc is { } profileUtc ? profileUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@OpportunityLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = score.OpportunityLastSyncedUtc is { } sourceUtc ? sourceUtc : DBNull.Value
        });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string? ReadString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
