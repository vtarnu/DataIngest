using System.Data;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Data;

public sealed record SamEntityRefreshClaim(Guid SamEntityId, string Uei, Guid LeaseId, DateTime LastVerifiedUtc);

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
        string? primaryNaics,
        bool hasPrimaryNaics,
        SamEntityRefreshClaim? refreshClaim,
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
        command.Parameters.Add(new SqlParameter("@PrimaryNaics", SqlDbType.NVarChar, 6) { Value = (object?)primaryNaics ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@HasPrimaryNaics", SqlDbType.Bit) { Value = hasPrimaryNaics });
        if (refreshClaim is not null)
        {
            command.Parameters.Add("@RefreshSamEntityId", SqlDbType.UniqueIdentifier).Value = refreshClaim.SamEntityId;
            command.Parameters.Add("@RefreshLeaseId", SqlDbType.UniqueIdentifier).Value = refreshClaim.LeaseId;
            command.Parameters.Add("@RefreshLastVerifiedUtc", SqlDbType.DateTime2).Value = refreshClaim.LastVerifiedUtc;
        }

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid samEntityId
            ? samEntityId
            : throw new InvalidOperationException("The SAM entity upsert was superseded or did not return an entity identifier.");
    }

    public async Task<SamEntityRefreshClaim?> ClaimRefreshAsync(int dailyLimit, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_SamEntityRefresh_Claim";
        command.Parameters.Add("@DailyLimit", SqlDbType.Int).Value = dailyLimit;
        return await DatabaseOperationLog.ExecuteAsync(logger, command, cancellationToken, async (query, token) =>
        {
            await using var reader = await query.ExecuteReaderAsync(CommandBehavior.SingleRow, token);
            return await reader.ReadAsync(token)
                ? new SamEntityRefreshClaim(reader.GetGuid(0), reader.GetString(1), reader.GetGuid(2), reader.GetDateTime(3))
                : null;
        });
    }

    public async Task<bool> RecordNoMatchAsync(SamEntityRefreshClaim claim, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_SamEntityRefresh_RecordNoMatch";
        command.Parameters.Add("@SamEntityId", SqlDbType.UniqueIdentifier).Value = claim.SamEntityId;
        command.Parameters.Add("@LeaseId", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@LastVerifiedUtc", SqlDbType.DateTime2).Value = claim.LastVerifiedUtc;
        var result = await DatabaseOperationLog.ExecuteAsync(
            logger, command, cancellationToken, (query, token) => query.ExecuteScalarAsync(token));
        return result is bool applied
            ? applied
            : throw new InvalidOperationException("The SAM refresh no-match update returned an unexpected result.");
    }

    public async Task<bool> ReleaseRefreshAsync(
        SamEntityRefreshClaim claim, int retryMinutes, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_SamEntityRefresh_Release";
        command.Parameters.Add("@SamEntityId", SqlDbType.UniqueIdentifier).Value = claim.SamEntityId;
        command.Parameters.Add("@LeaseId", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        command.Parameters.Add("@RetryMinutes", SqlDbType.Int).Value = retryMinutes;
        var result = await DatabaseOperationLog.ExecuteAsync(
            logger, command, cancellationToken, (query, token) => query.ExecuteScalarAsync(token));
        return result is bool updated
            ? updated
            : throw new InvalidOperationException("The SAM refresh release returned an unexpected result.");
    }
}
