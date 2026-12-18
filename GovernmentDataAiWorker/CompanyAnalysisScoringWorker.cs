using GovernmentDataAiWorker.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace GovernmentDataAiWorker;

public sealed class CompanyAnalysisScoringWorker(
    CompanyAnalysisRepository jobs,
    OpportunityShortlistRepository shortlist,
    IConfiguration configuration,
    IOptions<WorkerOptions> options,
    ILogger<CompanyAnalysisScoringWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var versions = ShortlistVersions.FromConfiguration(configuration);
        while (!stoppingToken.IsCancellationRequested)
        {
            CompanyAnalysisClaim? claim = null;
            var phase = "schedule";
            try
            {
                claim = await jobs.ClaimAsync(phase, stoppingToken);
                if (claim is null)
                {
                    phase = "scoring";
                    claim = await jobs.ClaimAsync(phase, stoppingToken);
                }
                if (claim is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                    continue;
                }

                if (phase == "schedule")
                    await shortlist.ScheduleForAnalysisAsync(versions, claim, stoppingToken);
                else
                {
                    var state = await jobs.AdvanceScoringAsync(claim, versions, options.Value.PollIntervalSeconds, stoppingToken);
                    if (state == "failed")
                        logger.LogWarning("Company analysis scoring failed for {CompanyProfileId}; a new request is required.", claim.CompanyProfileId);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (SqlException exception) when (exception.Number == 50222)
            {
                logger.LogInformation("Discarded obsolete company analysis lease for {CompanyProfileId}.", claim?.CompanyProfileId);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Company analysis {Phase} phase failed for {CompanyProfileId}.", phase, claim?.CompanyProfileId);
                if (claim is null)
                    await Task.Delay(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds), stoppingToken);
                else
                    await ReleaseAsync(claim, phase, stoppingToken);
            }
        }
    }

    private async Task ReleaseAsync(CompanyAnalysisClaim claim, string phase, CancellationToken ct)
    {
        try
        {
            if (!await jobs.ReleaseAsync(claim, phase, claim.Failures >= 2, true, options.Value.PollIntervalSeconds, ct))
                logger.LogInformation("Company analysis lease was no longer current for {CompanyProfileId}.", claim.CompanyProfileId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not release company analysis lease for {CompanyProfileId}.", claim.CompanyProfileId);
        }
    }
}
