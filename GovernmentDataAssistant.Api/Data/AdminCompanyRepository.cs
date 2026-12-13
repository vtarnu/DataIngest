using System.Data;
using GovernmentDataAssistant.Api.Models;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Data;

public sealed class AdminCompanyRepository(
    string connectionString,
    ILogger<AdminCompanyRepository> logger)
{
    public async Task<IReadOnlyList<AdminCompanySummary>> GetAllAsync(string? searchText, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_Admin_AICompany_List";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@SearchText", SqlDbType.NVarChar, 100)
        {
            Value = (object?)searchText?.Trim() ?? DBNull.Value
        });

        return await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            async (query, token) =>
            {
                var companies = new List<AdminCompanySummary>();
                await using var reader = await query.ExecuteReaderAsync(token);
                while (await reader.ReadAsync(token))
                {
                    companies.Add(new AdminCompanySummary(
                        reader.GetGuid(0),
                        reader.IsDBNull(1) ? null : reader.GetString(1),
                        reader.IsDBNull(2) ? null : reader.GetString(2)));
                }

                return companies;
            },
            companies => companies.Count);
    }

    public async Task<Guid?> GetCompanyIdAsync(Guid companyId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_Admin_AICompany_Get";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = companyId });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid existingCompanyId ? existingCompanyId : null;
    }
}
