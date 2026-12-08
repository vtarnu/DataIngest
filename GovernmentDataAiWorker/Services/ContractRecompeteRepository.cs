using System.Data;
using Microsoft.Data.SqlClient;
using GovernmentDataAiWorker.Models.ContractRecompetes;

namespace GovernmentDataAiWorker.Services;

public sealed class ContractRecompeteRepository(string connectionString)
{
    public async Task<IReadOnlyList<AiContractAwardRecord>> GetPendingAsync(
        Guid? afterContractAwardId,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIContractRecompete_GetPending";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@AfterContractAwardId", SqlDbType.UniqueIdentifier)
        {
            Value = afterContractAwardId is { } id ? id : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize });

        var contracts = new List<AiContractAwardRecord>(batchSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            contracts.Add(new AiContractAwardRecord(
                reader.GetGuid(0),
                reader.GetString(1),
                ReadString(reader, 2),
                ReadString(reader, 3),
                ReadString(reader, 4),
                ReadString(reader, 5),
                ReadString(reader, 6),
                ReadString(reader, 7),
                ReadString(reader, 8),
                ReadString(reader, 9),
                ReadDecimal(reader, 10),
                ReadDecimal(reader, 11),
                ReadDecimal(reader, 12),
                ReadDate(reader, 13),
                ReadDate(reader, 14),
                ReadDate(reader, 15),
                ReadDate(reader, 16),
                ReadString(reader, 17),
                ReadString(reader, 18),
                reader.IsDBNull(19) ? null : reader.GetDateTime(19)));
        }

        return contracts;
    }

    public async Task SaveAsync(
        AiContractRecompete recompete,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AIContractRecompete_Upsert";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@Id", SqlDbType.UniqueIdentifier) { Value = recompete.Id });
        command.Parameters.Add(new SqlParameter("@ContractAwardId", SqlDbType.UniqueIdentifier) { Value = recompete.ContractAwardId });
        command.Parameters.Add(new SqlParameter("@SourceLastSyncedUtc", SqlDbType.DateTime2)
        {
            Value = recompete.SourceLastSyncedUtc is { } syncedUtc ? syncedUtc : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@IncumbentVendor", SqlDbType.NVarChar, 1000)
        {
            Value = (object?)recompete.IncumbentVendor ?? DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@EstimatedRecompeteDate", SqlDbType.Date)
        {
            Value = recompete.EstimatedRecompeteDate is { } recompeteDate ? recompeteDate.ToDateTime(TimeOnly.MinValue) : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@ConfidenceScore", SqlDbType.Decimal)
        {
            Precision = 5,
            Scale = 2,
            Value = recompete.ConfidenceScore
        });
        command.Parameters.Add(new SqlParameter("@RecommendedPreparationDate", SqlDbType.Date)
        {
            Value = recompete.RecommendedPreparationDate is { } preparationDate ? preparationDate.ToDateTime(TimeOnly.MinValue) : DBNull.Value
        });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string? ReadString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static decimal? ReadDecimal(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);

    private static DateOnly? ReadDate(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : DateOnly.FromDateTime(reader.GetDateTime(ordinal));
}
