using System.Data;
using System.Text.Json;
using GovernmentDataAssistant.Api.Models.Email;
using Microsoft.Data.SqlClient;
using OpportunityAi;

namespace GovernmentDataAssistant.Api.Data;

public sealed class EmailSubscriptionRepository(
    string connectionString,
    IConfiguration configuration,
    ILogger<EmailSubscriptionRepository> logger)
{
    public async Task<EmailSubscriptionPreference?> GetAsync(
        Guid userId,
        Guid companyProfileId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_EmailSubscription_Get";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier) { Value = companyProfileId });

        return await DatabaseOperationLog.ExecuteAsync<EmailSubscriptionPreference?>(
            logger,
            command,
            cancellationToken,
            async (query, token) =>
            {
                await using var reader = await query.ExecuteReaderAsync(CommandBehavior.SingleRow, token);
                if (!await reader.ReadAsync(token) || !reader.GetBoolean(0))
                {
                    return null;
                }

                return new EmailSubscriptionPreference(reader.GetBoolean(1), reader.GetBoolean(2));
            });
    }

    public async Task<EmailSubscriptionPreference> SetAsync(
        Guid userId,
        Guid companyProfileId,
        bool enabled,
        bool? includeGrants,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_EmailSubscription_Set";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier) { Value = userId });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier) { Value = companyProfileId });
        command.Parameters.Add(new SqlParameter("@IsEnabled", SqlDbType.Bit) { Value = enabled });
        command.Parameters.Add(new SqlParameter("@IncludeGrants", SqlDbType.Bit)
        {
            Value = includeGrants is { } include ? include : DBNull.Value
        });
        return await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            async (query, token) =>
            {
                await using var reader = await query.ExecuteReaderAsync(CommandBehavior.SingleRow, token);
                if (!await reader.ReadAsync(token))
                {
                    throw new InvalidOperationException("The email subscription procedure did not return its preference state.");
                }

                return new EmailSubscriptionPreference(reader.GetBoolean(0), reader.GetBoolean(1));
            });
    }

    public Task<IReadOnlyList<AiDigestDelivery>> ClaimDueAsync(CancellationToken cancellationToken) =>
        ClaimAsync(null, null, cancellationToken);

    public Task<IReadOnlyList<AiDigestDelivery>> ClaimForSendNowAsync(
        Guid userId,
        Guid companyProfileId,
        CancellationToken cancellationToken) =>
        ClaimAsync(userId, companyProfileId, cancellationToken);

    private async Task<IReadOnlyList<AiDigestDelivery>> ClaimAsync(
        Guid? userId,
        Guid? companyProfileId,
        CancellationToken cancellationToken)
    {
        if (userId.HasValue != companyProfileId.HasValue)
        {
            throw new ArgumentException("Both userId and companyProfileId must be specified together.");
        }

        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_EmailSubscription_ClaimDue";
        command.CommandTimeout = 60;
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.UniqueIdentifier)
        {
            Value = userId.HasValue ? (object)userId.Value : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier)
        {
            Value = companyProfileId.HasValue ? (object)companyProfileId.Value : DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@ProfilePromptVersion", SqlDbType.NVarChar, 100)
            { Value = OpportunityAiVersion.ProfilePrompt });
        command.Parameters.Add(new SqlParameter("@ScorePromptVersion", SqlDbType.NVarChar, 100)
            { Value = OpportunityAiVersion.ScorePrompt });
        command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200)
            { Value = OpportunityAiVersion.Model(configuration) });

        return await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            async (query, token) =>
            {
                var deliveries = new List<AiDigestDelivery>();
                await using var reader = await query.ExecuteReaderAsync(token);
                while (await reader.ReadAsync(token))
                {
                    var opportunitiesJson = reader.GetString(3);
                    var opportunities = JsonSerializer.Deserialize<List<AiDigestOpportunity>>(
                        opportunitiesJson,
                        new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];

                    deliveries.Add(new AiDigestDelivery(
                        reader.GetGuid(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        opportunities,
                        reader.GetInt64(4),
                        reader.GetGuid(5)));
                }

                return deliveries;
            },
            deliveries => deliveries.Count);
    }

    public async Task MarkSentAsync(AiDigestDelivery delivery, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_EmailSubscription_MarkSent";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@SubscriptionId", SqlDbType.UniqueIdentifier) { Value = delivery.SubscriptionId });
        command.Parameters.Add(new SqlParameter("@ClaimId", SqlDbType.UniqueIdentifier) { Value = delivery.ClaimId });
        command.Parameters.Add(new SqlParameter("@RequestVersion", SqlDbType.BigInt) { Value = delivery.RequestVersion });
        await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static async (query, token) =>
            {
                await query.ExecuteNonQueryAsync(token);
                return true;
            });
    }
}
