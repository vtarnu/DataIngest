using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.OpportunityEmbeddings;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public sealed class OpportunityEmbeddingRepository(string connectionString)
{
    public async Task<IReadOnlyList<AiOpportunityRecord>> GetPendingAsync(
        Guid? afterOpportunityId,
        int batchSize,
        string embeddingVersion,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIOpportunityEmbedding_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterOpportunityId", SqlDbType.UniqueIdentifier)
        {
            Value = afterOpportunityId is { } id ? id : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });
        command.Parameters.Add(new SqlParameter("@EmbeddingVersion", SqlDbType.VarChar, 50) { Value = embeddingVersion });

        var opportunities = new List<AiOpportunityRecord>(batchSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            opportunities.Add(new AiOpportunityRecord(
                reader.GetGuid(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6)));
        }

        return opportunities;
    }

    public async Task SaveAsync(AiOpportunityEmbedding embedding, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIOpportunityEmbedding_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@OpportunityId", SqlDbType.UniqueIdentifier) { Value = embedding.OpportunityId });
        command.Parameters.Add(new SqlParameter("@SourceLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = embedding.SourceLastSyncedUtc is { } syncedUtc ? syncedUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@EmbeddingVersion", SqlDbType.VarChar, 50) { Value = embedding.EmbeddingVersion });
        command.Parameters.Add(new SqlParameter("@EmbeddingJson", SqlDbType.NVarChar, -1) { Value = embedding.EmbeddingJson });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
