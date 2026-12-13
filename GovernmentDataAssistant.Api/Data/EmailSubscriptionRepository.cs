using System.Data;
using System.Text.Json;
using GovernmentDataAssistant.Api.Models.Email;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Data;

public sealed class EmailSubscriptionRepository(
    string connectionString,
    ILogger<EmailSubscriptionRepository> logger)
{
    public async Task<bool?> GetEnabledAsync(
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

        return await DatabaseOperationLog.ExecuteAsync<bool?>(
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

                return reader.GetBoolean(1);
            });
    }

    public async Task<bool> SetEnabledAsync(
        Guid userId,
        Guid companyProfileId,
        bool enabled,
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
        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is bool actualEnabled
            ? actualEnabled
            : throw new InvalidOperationException("The email subscription procedure did not return its enabled state.");
    }

    public async Task<IReadOnlyList<AiDigestDelivery>> ClaimDueAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_EmailSubscription_ClaimDue";
        command.CommandTimeout = 60;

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
                        opportunities));
                }

                return deliveries;
            },
            deliveries => deliveries.Count);
    }

    public async Task MarkSentAsync(Guid subscriptionId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_EmailSubscription_MarkSent";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@SubscriptionId", SqlDbType.UniqueIdentifier) { Value = subscriptionId });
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
