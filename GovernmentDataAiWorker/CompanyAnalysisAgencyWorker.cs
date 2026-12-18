using System.Net;
using System.Text.Json;
using AiUsage;
using GovernmentDataAiWorker.Models.AgencyRecommendations;
using GovernmentDataAiWorker.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace GovernmentDataAiWorker;

public sealed class CompanyAnalysisAgencyWorker(
    CompanyAnalysisRepository jobs,
    AgencyRecommendationRepository agencies,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<WorkerOptions> options,
    ILogger<CompanyAnalysisAgencyWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var versions = ShortlistVersions.FromConfiguration(configuration);
        while (!stoppingToken.IsCancellationRequested)
        {
            CompanyAnalysisClaim? claim = null;
            try
            {
                claim = await jobs.ClaimAsync("agency", stoppingToken);
                if (claim is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                    continue;
                }

                await ProcessAsync(claim, versions, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (SqlException exception) when (exception.Number == 50222)
            {
                logger.LogInformation("Discarded obsolete agency analysis for {CompanyProfileId}.", claim?.CompanyProfileId);
            }
            catch (SqlException exception) when (exception.Number == 50223 && claim is not null)
            {
                logger.LogInformation("Company evidence changed during agency analysis for {CompanyProfileId}.", claim.CompanyProfileId);
                await ReleaseAsync(claim, false, false, 5, stoppingToken);
            }
            catch (AiUsageUnavailableException exception) when (claim is not null)
            {
                logger.LogWarning("Agency analysis deferred: {Reason}", exception.Message);
                await ReleaseAsync(claim, false, false, options.Value.PollIntervalSeconds, stoppingToken);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests && claim is not null)
            {
                logger.LogWarning("Agency analysis deferred because Azure OpenAI is rate limited.");
                await ReleaseAsync(claim, false, false, options.Value.PollIntervalSeconds, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Agency analysis failed for {CompanyProfileId}.", claim?.CompanyProfileId);
                if (claim is null)
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                else
                    await ReleaseAsync(claim, claim.Failures >= 2, true, options.Value.PollIntervalSeconds, stoppingToken);
            }
        }
    }

    private async Task ProcessAsync(CompanyAnalysisClaim claim, ShortlistVersions versions, CancellationToken ct)
    {
        var state = await jobs.AdvanceAgencyAsync(claim, versions, ct);
        if (state == "failed")
            logger.LogWarning("Agency analysis input changed for {CompanyProfileId}; a new request is required.", claim.CompanyProfileId);
        if (state != "pending")
            return;

        var pending = await agencies.GetPendingForCompanyAsync(claim.CompanyProfileId, ct, claim.RequestVersion);
        if (pending.Count == 0)
        {
            if (await jobs.AdvanceAgencyAsync(claim, versions, ct) == "pending")
                throw new InvalidOperationException("The selected agency recommendation could not be resolved.");
            return;
        }
        if (!await jobs.RenewAsync(claim, ct))
            return;

        var input = pending[0];
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAgencyRecommendationService>()
            .GenerateRecommendationAsync(input, ct);
        if (!await jobs.RenewAsync(claim, ct))
            return;

        var recommendation = new AiAgencyRecommendation(
            Guid.NewGuid(), input.CompanyId, input.AgencyName, result.RecommendationScore,
            JsonSerializer.Serialize(new { result.Rationale, result.SupportingEvidence, result.Uncertainties }),
            input.CompanyProfileGeneratedUtc, input.SourceLastSyncedUtc, input.SourceInputHash,
            input.PromptVersion, input.ModelVersion);
        await agencies.SaveAsync(recommendation, ct, claim);
        await ReleaseAsync(claim, false, false, 0, ct, true);
    }

    private async Task ReleaseAsync(
        CompanyAnalysisClaim claim, bool failed, bool incrementFailures, int delaySeconds, CancellationToken ct,
        bool resetFailures = false)
    {
        try
        {
            if (!await jobs.ReleaseAsync(claim, "agency", failed, incrementFailures, delaySeconds, ct, resetFailures))
                logger.LogInformation("Agency analysis lease was no longer current for {CompanyProfileId}.", claim.CompanyProfileId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not release agency analysis lease for {CompanyProfileId}.", claim.CompanyProfileId);
        }
    }
}
