using System.Data;
using Microsoft.Data.SqlClient;
using OpportunityAi;

namespace GovernmentDataAiWorker.Services;

public sealed record CompanyAnalysisClaim(Guid CompanyProfileId, long RequestVersion, Guid LeaseId, int Failures);

public sealed class CompanyAnalysisRepository(string connectionString, IConfiguration configuration)
{
    public Task<CompanyAnalysisClaim?> ClaimCompanyAsync(CancellationToken ct) => ClaimAsync("company", ct);

    public async Task<CompanyAnalysisClaim?> ClaimAsync(string phase, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_AiCompanyAnalysis_Claim";
        command.Parameters.Add("@Phase", SqlDbType.VarChar, 12).Value = phase;
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new(reader.GetGuid(0), reader.GetInt64(1), reader.GetGuid(2), reader.GetInt32(5))
            : null;
    }

    public async Task<bool> RenewAsync(CompanyAnalysisClaim claim, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_Renew", claim);
        return await ReadUpdatedAsync(command, ct);
    }

    public async Task<string> AdvanceCompanyAsync(CompanyAnalysisClaim claim, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_CompanyState", claim);
        command.CommandTimeout = 120;
        command.Parameters.Add("@PromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
        command.Parameters.Add("@ModelVersion", SqlDbType.NVarChar, 200).Value = OpportunityAiVersion.ProfileModel(configuration);
        var result = await command.ExecuteScalarAsync(ct) as string;
        return result is "lost" or "pending" or "advanced" or "skipped"
            ? result
            : throw new InvalidOperationException("Unexpected company analysis state.");
    }

    public async Task<bool> ReleaseCompanyAsync(
        CompanyAnalysisClaim claim, bool failed, bool incrementFailures, int delaySeconds, CancellationToken ct) =>
        await ReleaseAsync(claim, "company", failed, incrementFailures, delaySeconds, ct);

    public async Task<bool> ReleaseAsync(
        CompanyAnalysisClaim claim, string phase, bool failed, bool incrementFailures, int delaySeconds,
        CancellationToken ct, bool resetFailures = false)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_Release", claim);
        command.Parameters.Add("@Status", SqlDbType.VarChar, 12).Value = failed ? "failed" : "queued";
        command.Parameters.Add("@Phase", SqlDbType.VarChar, 12).Value = phase;
        command.Parameters.Add("@DelaySeconds", SqlDbType.Int).Value = delaySeconds;
        command.Parameters.Add("@IncrementFailures", SqlDbType.Bit).Value = incrementFailures;
        command.Parameters.Add("@ResetFailures", SqlDbType.Bit).Value = resetFailures;
        return await ReadUpdatedAsync(command, ct);
    }

    public async Task<string> AdvanceScoringAsync(
        CompanyAnalysisClaim claim, ShortlistVersions versions, int delaySeconds, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_ScoringState", claim);
        command.CommandTimeout = 120;
        command.Parameters.Add("@ProfilePromptVersion", SqlDbType.NVarChar, 100).Value = versions.ProfilePrompt;
        command.Parameters.Add("@ProfileModelVersion", SqlDbType.NVarChar, 200).Value = versions.ProfileModel;
        command.Parameters.Add("@ScorePromptVersion", SqlDbType.NVarChar, 100).Value = versions.ScorePrompt;
        command.Parameters.Add("@ScoreModelVersion", SqlDbType.NVarChar, 200).Value = versions.ScoreModel;
        command.Parameters.Add("@DelaySeconds", SqlDbType.Int).Value = delaySeconds;
        var result = await command.ExecuteScalarAsync(ct) as string;
        return result is "lost" or "waiting" or "advanced" or "failed"
            ? result
            : throw new InvalidOperationException("Unexpected company scoring state.");
    }

    public async Task<string> AdvanceAgencyAsync(
        CompanyAnalysisClaim claim, ShortlistVersions versions, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_AgencyState", claim);
        command.CommandTimeout = 120;
        var profileModel = OpportunityAiVersion.ProfileModel(configuration);
        command.Parameters.Add("@CompanyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
        command.Parameters.Add("@CompanyModelVersion", SqlDbType.NVarChar, 200).Value = profileModel;
        command.Parameters.Add("@ProfilePromptVersion", SqlDbType.NVarChar, 100).Value = versions.ProfilePrompt;
        command.Parameters.Add("@ProfileModelVersion", SqlDbType.NVarChar, 200).Value = versions.ProfileModel;
        command.Parameters.Add("@ScorePromptVersion", SqlDbType.NVarChar, 100).Value = versions.ScorePrompt;
        command.Parameters.Add("@ScoreModelVersion", SqlDbType.NVarChar, 200).Value = versions.ScoreModel;
        command.Parameters.Add("@AgencyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.AgencyRecommendationPrompt;
        command.Parameters.Add("@AgencyModelVersion", SqlDbType.NVarChar, 200).Value = profileModel;
        var result = await command.ExecuteScalarAsync(ct) as string;
        return result is "lost" or "pending" or "completed" or "failed"
            ? result
            : throw new InvalidOperationException("Unexpected agency analysis state.");
    }

    public async Task<string> SelectCompetitorsAsync(CompanyAnalysisClaim claim, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_CompetitorSelect", claim);
        command.CommandTimeout = 120;
        command.Parameters.Add("@CompanyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
        command.Parameters.Add("@CompanyModelVersion", SqlDbType.NVarChar, 200).Value = OpportunityAiVersion.ProfileModel(configuration);
        var result = await command.ExecuteScalarAsync(ct) as string;
        return result is "lost" or "ready" or "failed"
            ? result
            : throw new InvalidOperationException("Unexpected competitor selection state.");
    }

    public async Task<string> ProcessCompetitorAsync(CompanyAnalysisClaim claim, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_CompetitorProcess", claim);
        command.CommandTimeout = 120;
        command.Parameters.Add("@CompanyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
        command.Parameters.Add("@CompanyModelVersion", SqlDbType.NVarChar, 200).Value = OpportunityAiVersion.ProfileModel(configuration);
        var result = await command.ExecuteScalarAsync(ct) as string;
        return result is "lost" or "processed" or "empty" or "failed"
            ? result
            : throw new InvalidOperationException("Unexpected competitor processing state.");
    }

    public async Task<string> AdvanceCompetitorsAsync(CompanyAnalysisClaim claim, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = CreateLeaseCommand(connection, "dbo.usp_AiCompanyAnalysis_CompetitorState", claim);
        command.CommandTimeout = 120;
        command.Parameters.Add("@CompanyPromptVersion", SqlDbType.NVarChar, 100).Value = OpportunityAiVersion.CompanyProfilePrompt;
        command.Parameters.Add("@CompanyModelVersion", SqlDbType.NVarChar, 200).Value = OpportunityAiVersion.ProfileModel(configuration);
        var result = await command.ExecuteScalarAsync(ct) as string;
        return result is "lost" or "pending" or "advanced" or "failed"
            ? result
            : throw new InvalidOperationException("Unexpected competitor analysis state.");
    }

    private static async Task<bool> ReadUpdatedAsync(SqlCommand command, CancellationToken ct) =>
        await command.ExecuteScalarAsync(ct) is bool updated
            ? updated
            : throw new InvalidOperationException("The company analysis lease operation returned an unexpected result.");

    private static SqlCommand CreateLeaseCommand(SqlConnection connection, string procedure, CompanyAnalysisClaim claim)
    {
        var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = procedure;
        command.Parameters.Add("@CompanyProfileId", SqlDbType.UniqueIdentifier).Value = claim.CompanyProfileId;
        command.Parameters.Add("@RequestVersion", SqlDbType.BigInt).Value = claim.RequestVersion;
        command.Parameters.Add("@LeaseId", SqlDbType.UniqueIdentifier).Value = claim.LeaseId;
        return command;
    }
}
