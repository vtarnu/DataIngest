using System.Data;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Models.Users;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Services;

public interface ICompanyAnalysisService
{
    Task<CompanyAnalysisResponse?> GetAsync(Guid userId, Guid companyProfileId, CancellationToken cancellationToken);
    Task<CompanyAnalysisRequestResult> RequestAsync(Guid userId, Guid companyProfileId, CancellationToken cancellationToken);
}

public enum CompanyAnalysisRequestResult { Accepted, NotFound, InvalidProfile }

public sealed class CompanyAnalysisService(
    string connectionString,
    ILogger<CompanyAnalysisService> logger) : ICompanyAnalysisService
{
    public async Task<CompanyAnalysisResponse?> GetAsync(
        Guid userId, Guid companyProfileId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COALESCE(job.Status, 'not_requested'), job.RequestVersion, job.RequestedUtc, job.CompletedUtc
            FROM dbo.CompanyProfiles AS profile
            LEFT JOIN dbo.AiCompanyAnalysis AS job ON job.CompanyProfileId = profile.Id
            WHERE profile.Id = @company
              AND EXISTS (SELECT 1 FROM dbo.CompanyProfileUsers AS membership
                          WHERE membership.CompanyProfileId = profile.Id
                            AND membership.UserId = @user AND membership.IsActive = 1);
            """;
        command.Parameters.Add("@company", SqlDbType.UniqueIdentifier).Value = companyProfileId;
        command.Parameters.Add("@user", SqlDbType.UniqueIdentifier).Value = userId;
        return await DatabaseOperationLog.ExecuteAsync(
            logger, command, cancellationToken, async (query, token) =>
            {
                await using var reader = await query.ExecuteReaderAsync(CommandBehavior.SingleRow, token);
                if (!await reader.ReadAsync(token))
                    return null;
                return new CompanyAnalysisResponse(
                    reader.GetString(0),
                    reader.IsDBNull(1) ? null : reader.GetInt64(1),
                    ReadUtc(reader, 2),
                    ReadUtc(reader, 3));
            });
    }

    public async Task<CompanyAnalysisRequestResult> RequestAsync(
        Guid userId, Guid companyProfileId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_CompanyAnalysis_Request";
        command.Parameters.Add("@CompanyProfileId", SqlDbType.UniqueIdentifier).Value = companyProfileId;
        command.Parameters.Add("@UserId", SqlDbType.UniqueIdentifier).Value = userId;
        var result = await DatabaseOperationLog.ExecuteAsync(
            logger, command, cancellationToken, (query, token) => query.ExecuteScalarAsync(token));
        return result switch
        {
            "accepted" => CompanyAnalysisRequestResult.Accepted,
            "not_found" => CompanyAnalysisRequestResult.NotFound,
            "invalid_profile" => CompanyAnalysisRequestResult.InvalidProfile,
            _ => throw new InvalidOperationException("The company analysis request returned an unexpected result.")
        };
    }

    private static DateTimeOffset? ReadUtc(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal)
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc));
}
