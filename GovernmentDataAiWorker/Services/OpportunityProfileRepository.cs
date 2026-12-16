using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.OpportunityProfiles;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public sealed class OpportunityProfileRepository(string connectionString)
{
    public async Task<IReadOnlyList<AiOpportunityRecord>> GetPendingAsync(
        Guid? afterOpportunityId,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIOpportunityProfile_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterOpportunityId", SqlDbType.UniqueIdentifier)
        {
            Value = afterOpportunityId is { } id ? id : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });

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
                reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8)));
        }

        return opportunities;
    }

    public async Task SaveAsync(
        AiOpportunityProfile profile,
        DateTime? sourceLastSyncedUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIOpportunityProfile_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.AddWithValue("@OpportunityId", profile.OpportunityId);
        command.Parameters.Add(new SqlParameter("@SourceLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = sourceLastSyncedUtc is { } lastSyncedUtc ? lastSyncedUtc : DBNull.Value
        });
        command.Parameters.AddWithValue("@Summary", profile.Summary);
        command.Parameters.AddWithValue("@KeywordsJson", profile.KeywordsJson);
        command.Parameters.AddWithValue("@RequiredCapabilitiesJson", profile.RequiredCapabilitiesJson);
        command.Parameters.AddWithValue("@RecommendedBusinessTypesJson", profile.RecommendedBusinessTypesJson);
        command.Parameters.AddWithValue("@ComplexityScore", profile.ComplexityScore);
        command.Parameters.AddWithValue("@EstimatedContractSizeCategory", profile.EstimatedContractSizeCategory);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
