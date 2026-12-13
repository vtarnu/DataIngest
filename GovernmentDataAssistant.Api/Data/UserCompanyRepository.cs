using System.Data;
using GovernmentDataAssistant.Api.Models.Users;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Data;

public sealed class UserCompanyRepository(
    string connectionString,
    ILogger<UserCompanyRepository> logger)
{
    public async Task<Guid> UpsertUserAsync(
        string issuer,
        string subject,
        string? email,
        bool emailVerified,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_User_Upsert";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@Issuer", SqlDbType.NVarChar, 500) { Value = issuer });
        command.Parameters.Add(new SqlParameter("@Subject", SqlDbType.NVarChar, 200) { Value = subject });
        command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, 320) { Value = (object?)email ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@EmailVerified", SqlDbType.Bit) { Value = emailVerified });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid userId
            ? userId
            : throw new InvalidOperationException("The user upsert procedure did not return a user identifier.");
    }

    public async Task<DateTime> GetUserCreatedAtAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_User_GetCreatedAt";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });
        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is DateTime createdAt
            ? createdAt
            : throw new InvalidOperationException("The user lookup procedure did not return a creation timestamp.");
    }

    public async Task<IReadOnlyList<CompanyProfileResponse>> GetCompanyProfilesAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_CompanyProfile_ListForUser";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });

        return await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            async (query, token) =>
            {
                var profiles = new List<CompanyProfileResponse>();
                await using var reader = await query.ExecuteReaderAsync(token);
                while (await reader.ReadAsync(token))
                {
                    profiles.Add(ReadCompanyProfile(reader));
                }

                return profiles;
            },
            profiles => profiles.Count);
    }

    public async Task<CompanyProfileResponse?> GetCompanyProfileAsync(
        Guid userId,
        Guid companyProfileId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_CompanyProfile_GetForUser";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier) { Value = companyProfileId });

        return await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            async (query, token) =>
            {
                await using var reader = await query.ExecuteReaderAsync(CommandBehavior.SingleRow, token);
                return await reader.ReadAsync(token) ? ReadCompanyProfile(reader) : null;
            });
    }

    public async Task<Guid> CreateCompanyProfileAsync(
        Guid userId,
        CreateCompanyProfileRequest profile,
        Guid? samEntityId,
        string? samUei,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_CompanyProfile_Create";
        command.CommandTimeout = 30;
        AddCompanyProfileParameters(command, profile.CompanyName, profile.Website, profile.Description,
            profile.Capabilities, profile.PrimaryNAICS, samEntityId, samUei);
        command.Parameters.Add(new SqlParameter("@CreatedByUserId", SqlDbType.UniqueIdentifier) { Value = userId });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid companyProfileId
            ? companyProfileId
            : throw new InvalidOperationException("The company profile creation procedure did not return an identifier.");
    }

    public async Task<bool> UpdateCompanyProfileAsync(
        Guid userId,
        Guid companyProfileId,
        UpdateCompanyProfileRequest profile,
        Guid? samEntityId,
        string? samUei,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_CompanyProfile_Update";
        command.CommandTimeout = 30;
        AddCompanyProfileParameters(command, profile.CompanyName, profile.Website, profile.Description,
            profile.Capabilities, profile.PrimaryNAICS, samEntityId, samUei);
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier) { Value = companyProfileId });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is bool updated && updated;
    }

    public async Task<Guid?> GetAiCompanyProfileIdAsync(
        Guid userId,
        Guid companyProfileId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_ResolveCompanyAIProfile";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier) { Value = companyProfileId });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid aiCompanyProfileId ? aiCompanyProfileId : null;
    }

    private static void AddCompanyProfileParameters(
        SqlCommand command,
        string companyName,
        string? website,
        string? description,
        string? capabilities,
        string? primaryNaics,
        Guid? samEntityId,
        string? samUei)
    {
        command.Parameters.Add(new SqlParameter("@CompanyName", SqlDbType.NVarChar, 250) { Value = companyName.Trim() });
        command.Parameters.Add(new SqlParameter("@Website", SqlDbType.NVarChar, 250) { Value = (object?)website ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, -1) { Value = (object?)description ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@Capabilities", SqlDbType.NVarChar, -1) { Value = (object?)capabilities ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@PrimaryNAICS", SqlDbType.NVarChar, 20) { Value = (object?)primaryNaics ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@SamEntityId", SqlDbType.UniqueIdentifier) { Value = samEntityId is { } entityId ? entityId : DBNull.Value });
        command.Parameters.Add(new SqlParameter("@SamUei", SqlDbType.NVarChar, 12) { Value = (object?)samUei ?? DBNull.Value });
    }

    private static CompanyProfileResponse ReadCompanyProfile(SqlDataReader reader) => new(
        reader.GetGuid(0),
        reader.GetString(1),
        ReadString(reader, 2),
        ReadString(reader, 3),
        ReadString(reader, 4),
        ReadString(reader, 5),
        reader.IsDBNull(6) ? null : reader.GetGuid(6),
        ReadString(reader, 7),
        ReadString(reader, 8),
        ReadString(reader, 9),
        reader.GetBoolean(10),
        reader.GetBoolean(11),
        reader.IsDBNull(12) ? null : reader.GetDateTime(12),
        reader.IsDBNull(13) ? null : reader.GetGuid(13),
        reader.GetDateTime(14),
        reader.GetDateTime(15),
        reader.GetGuid(16),
        reader.GetString(17));

    private static string? ReadString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
