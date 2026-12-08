using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.CompetitorProfiles;
using GovernmentDataAiWorker.Services;

namespace GovernmentDataAiWorker;

public sealed class CompetitorProfileWorker(
    CompetitorProfileRepository repository,
    IOptions<WorkerOptions> options,
    ILogger<CompetitorProfileWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        string? afterVendorName = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiCompetitorProfileRecord> profiles;
            try
            {
                profiles = await repository.GetPendingAsync(afterVendorName, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read competitor profiles for aggregation; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterVendorName = null;
                continue;
            }

            if (profiles.Count == 0)
            {
                afterVendorName = null;
                await timer.WaitForNextTickAsync(stoppingToken);
                continue;
            }

            foreach (var profile in profiles)
            {
                afterVendorName = profile.VendorName;
                try
                {
                    await repository.SaveAsync(profile, stoppingToken);
                    logger.LogInformation(
                        "Refreshed competitor profile for {VendorName} with observed award value {TotalObservedAwards}.",
                        profile.VendorName,
                        profile.TotalObservedAwards);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Competitor profile persistence failed for {VendorName}.", profile.VendorName);
                }
            }
        }
    }
}
