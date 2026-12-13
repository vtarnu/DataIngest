using System.Data;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Data;

public sealed class SamEntityRepository(
    string connectionString,
    ILogger<SamEntityRepository> logger)
{
    public async Task<Guid> UpsertVerifiedEntityAsync(
        string uei,
        string legalBusinessName,
        string? cageCode,
        string registrationStatus,
        bool isActiveRegistration,
        DateTime verifiedUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_SamEntity_UpsertVerified";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@Uei", SqlDbType.NVarChar, 12) { Value = uei });
        command.Parameters.Add(new SqlParameter("@LegalBusinessName", SqlDbType.NVarChar, 1000) { Value = legalBusinessName });
        command.Parameters.Add(new SqlParameter("@CageCode", SqlDbType.NVarChar, 20) { Value = (object?)cageCode ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@RegistrationStatus", SqlDbType.NVarChar, 100) { Value = registrationStatus });
        command.Parameters.Add(new SqlParameter("@IsActiveRegistration", SqlDbType.Bit) { Value = isActiveRegistration });
        command.Parameters.Add(new SqlParameter("@VerifiedUtc", SqlDbType.DateTime2) { Value = verifiedUtc });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid samEntityId
            ? samEntityId
            : throw new InvalidOperationException("The SAM entity upsert procedure did not return an entity identifier.");
    }
}
