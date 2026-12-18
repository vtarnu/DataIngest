using GovernmentDataAiWorker.Services;
using Microsoft.Extensions.Options;

namespace GovernmentDataAiWorker;

public sealed class CompanyAnalysisCompetitorWorker(
    CompanyAnalysisRepository jobs,
    IOptions<WorkerOptions> options,
    ILogger<CompanyAnalysisCompetitorWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            CompanyAnalysisClaim? claim = null;
            try
            {
                claim = await jobs.ClaimAsync("competitor", stoppingToken);
                if (claim is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                    continue;
                }

                var selection = await jobs.SelectCompetitorsAsync(claim, stoppingToken);
                if (selection == "failed")
                    logger.LogWarning("Competitor selection input changed for {CompanyProfileId}; a new request is required.", claim.CompanyProfileId);
                if (selection != "ready")
                    continue;
                var state = await jobs.AdvanceCompetitorsAsync(claim, stoppingToken);
                if (state == "failed")
                    logger.LogWarning("Competitor analysis input changed for {CompanyProfileId}; a new request is required.", claim.CompanyProfileId);
                if (state != "pending")
                    continue;

                var result = await jobs.ProcessCompetitorAsync(claim, stoppingToken);
                if (result == "failed")
                    logger.LogWarning("Competitor award evidence disappeared for {CompanyProfileId}; a new request is required.", claim.CompanyProfileId);
                if (result == "processed")
                    await ReleaseAsync(claim, false, false, 0, stoppingToken, true);
                else if (result == "empty")
                    throw new InvalidOperationException("The selected competitor could not be resolved.");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Competitor analysis failed for {CompanyProfileId}.", claim?.CompanyProfileId);
                if (claim is null)
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                else
                    await ReleaseAsync(claim, claim.Failures >= 2, true, options.Value.PollIntervalSeconds, stoppingToken);
            }
        }
    }

    private async Task ReleaseAsync(
        CompanyAnalysisClaim claim, bool failed, bool incrementFailures, int delaySeconds, CancellationToken ct,
        bool resetFailures = false)
    {
        try
        {
            if (!await jobs.ReleaseAsync(claim, "competitor", failed, incrementFailures, delaySeconds, ct, resetFailures))
                logger.LogInformation("Competitor analysis lease was no longer current for {CompanyProfileId}.", claim.CompanyProfileId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not release competitor analysis lease for {CompanyProfileId}.", claim.CompanyProfileId);
        }
    }
}
