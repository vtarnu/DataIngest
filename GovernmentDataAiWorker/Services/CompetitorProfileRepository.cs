using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.CompetitorProfiles;

namespace GovernmentDataAiWorker.Services;

public sealed class CompetitorProfileRepository(string connectionString)
{
    public async Task<IReadOnlyList<AiCompetitorProfileRecord>> GetPendingAsync(
        string? afterVendorName,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AICompetitorProfile_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterVendorName", SqlDbType.NVarChar, 1000)
        {
            Value = (object?)afterVendorName ?? DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });

        var profiles = new List<AiCompetitorProfileRecord>(batchSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            profiles.Add(new AiCompetitorProfileRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDateTime(4)));
        }

        return profiles;
    }

    public async Task SaveAsync(AiCompetitorProfileRecord profile, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AICompetitorProfile_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@VendorName", SqlDbType.NVarChar, 1000) { Value = profile.VendorName });
        command.Parameters.Add(new SqlParameter("@SourceLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = profile.SourceLastSyncedUtc is { } sourceUtc ? sourceUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@PrimaryNAICSJson", SqlDbType.NVarChar, -1) { Value = profile.PrimaryNaicsJson });
        command.Parameters.Add(new SqlParameter("@TopAgenciesJson", SqlDbType.NVarChar, -1) { Value = profile.TopAgenciesJson });
        command.Parameters.Add(new SqlParameter("@TotalObservedAwards", SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 2,
            Value = profile.TotalObservedAwards
        });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
