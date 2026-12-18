using System.Data;
using Microsoft.Data.SqlClient;
using OpportunityAi;

namespace GovernmentDataAssistant.Api.Data;

public sealed class AssistantDataRepository(
    string connectionString,
    IConfiguration configuration,
    ILogger<AssistantDataRepository> logger)
{
    public async Task<Guid?> GetCompanyIdAsync(string issuer, string subject, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Assistant_GetUserCompany";
        command.CommandTimeout = 30;
        command.Parameters.Add(new SqlParameter("@Issuer", SqlDbType.NVarChar, 500) { Value = issuer });
        command.Parameters.Add(new SqlParameter("@Subject", SqlDbType.NVarChar, 200) { Value = subject });

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        return result is Guid companyId ? companyId : null;
    }

    public Task<string> GetCompanyProfileAsync(Guid companyId, CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_GetCompanyProfile", cancellationToken,
            command => command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = companyId }));

    public Task<string> GetUserCompanyProfileAsync(Guid companyProfileId, CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_GetUserCompanyProfile", cancellationToken,
            command => command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier) { Value = companyProfileId }));

    public Task<string> SearchOpportunitiesAsync(
        Guid? companyId,
        Guid? companyProfileId,
        string? query,
        string? recommendation,
        string? opportunityKind,
        int limit,
        CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_SearchOpportunities", cancellationToken, command =>
        {
            command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier)
            {
                Value = companyId is { } id ? id : DBNull.Value
            });
            command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier)
            {
                Value = companyProfileId is { } profileId ? profileId : DBNull.Value
            });
            command.Parameters.Add(new SqlParameter("@Query", SqlDbType.NVarChar, 400) { Value = (object?)query ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Recommendation", SqlDbType.NVarChar, 50) { Value = (object?)recommendation ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@OpportunityKind", SqlDbType.NVarChar, 50) { Value = (object?)opportunityKind ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
            AddOpportunityVersions(command);
        });

    public Task<string> GetOpportunityDetailsAsync(
        Guid? companyId,
        Guid? companyProfileId,
        Guid opportunityId,
        CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_GetOpportunityDetails", cancellationToken, command =>
        {
            command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier)
            {
                Value = companyId is { } id ? id : DBNull.Value
            });
            command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier)
            {
                Value = companyProfileId is { } profileId ? profileId : DBNull.Value
            });
            command.Parameters.Add(new SqlParameter("@OpportunityId", SqlDbType.UniqueIdentifier) { Value = opportunityId });
            AddOpportunityVersions(command);
        });

    private void AddOpportunityVersions(SqlCommand command)
    {
        var model = OpportunityAiVersion.ModelOrNull(configuration);
        if (model is null)
            logger.LogWarning("Opportunity AI model version is missing or invalid; returning facts without customer scores.");
        command.Parameters.Add(new SqlParameter("@ProfilePromptVersion", SqlDbType.NVarChar, 100)
            { Value = OpportunityAiVersion.ProfilePrompt });
        command.Parameters.Add(new SqlParameter("@ScorePromptVersion", SqlDbType.NVarChar, 100)
            { Value = OpportunityAiVersion.ScorePrompt });
        command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200)
            { Value = (object?)model ?? DBNull.Value });
    }

    public Task<string> GetAgencyRecommendationsAsync(Guid companyId, Guid? companyProfileId, int limit, CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_GetAgencyRecommendations", cancellationToken, command =>
        {
            command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = companyId });
            command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier)
                { Value = companyProfileId is { } profileId ? profileId : DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
            command.Parameters.Add(new SqlParameter("@PromptVersion", SqlDbType.NVarChar, 100)
                { Value = OpportunityAiVersion.AgencyRecommendationPrompt });
            var model = OpportunityAiVersion.ProfileModelOrNull(configuration);
            if (model is null)
                logger.LogWarning("Profile AI model version is missing or invalid; withholding agency recommendations.");
            command.Parameters.Add(new SqlParameter("@ModelVersion", SqlDbType.NVarChar, 200)
                { Value = (object?)model ?? DBNull.Value });
        });

    public Task<string> SearchCompetitorsAsync(Guid? companyId, Guid? companyProfileId, string? naicsCode, int limit, CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_SearchCompetitors", cancellationToken, command =>
        {
            command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = companyId is { } id ? id : DBNull.Value });
            command.Parameters.Add(new SqlParameter("@CompanyProfileId", SqlDbType.UniqueIdentifier)
                { Value = companyProfileId is { } profileId ? profileId : DBNull.Value });
            command.Parameters.Add(new SqlParameter("@NaicsCode", SqlDbType.NVarChar, 20) { Value = (object?)naicsCode ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
        });

    public Task<string> SearchRecompetesAsync(Guid companyId, string? naicsCode, int limit, CancellationToken cancellationToken) =>
        ExecuteJsonProcedureAsync("dbo.usp_Assistant_SearchRecompetes", cancellationToken, command =>
        {
            command.Parameters.Add(new SqlParameter("@CompanyId", SqlDbType.UniqueIdentifier) { Value = companyId });
            command.Parameters.Add(new SqlParameter("@NaicsCode", SqlDbType.NVarChar, 20) { Value = (object?)naicsCode ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Limit", SqlDbType.Int) { Value = limit });
        });

    private async Task<string> ExecuteJsonProcedureAsync(
        string procedureName,
        CancellationToken cancellationToken,
        Action<SqlCommand> addParameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = procedureName;
        command.CommandTimeout = 30;
        addParameters(command);

        var result = await DatabaseOperationLog.ExecuteAsync(
            logger,
            command,
            cancellationToken,
            static (query, token) => query.ExecuteScalarAsync(token));
        if (result is null or DBNull)
        {
            throw new InvalidOperationException($"The assistant data procedure {procedureName} returned no JSON result.");
        }

        return Convert.ToString(result)
            ?? throw new InvalidOperationException($"The assistant data procedure {procedureName} returned a non-text result.");
    }
}
