using System.Text.Json;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.OpportunityProfiles;
using GovernmentDataAiWorker.Models.Shared;
using GovernmentDataAiWorker.Services;
using AiUsage;

namespace GovernmentDataAiWorker;

public sealed class OpportunityProfileWorker(
    OpportunityProfileRepository repository,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<OpportunityProfileWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        Guid? afterOpportunityId = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiOpportunityRecord> opportunities;
            try
            {
                opportunities = await repository.GetPendingAsync(
                    afterOpportunityId, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read opportunities for AI profiling; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterOpportunityId = null;
                continue;
            }

            if (opportunities.Count == 0)
            {
                afterOpportunityId = null;
                await timer.WaitForNextTickAsync(stoppingToken);
                continue;
            }

            foreach (var opportunity in opportunities)
            {
                afterOpportunityId = opportunity.Id;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<IOpportunityProfileService>();
                    var profile = await aiService.GenerateProfileAsync(opportunity, stoppingToken);
                    await repository.SaveAsync(
                        ToEntity(opportunity.Id, profile), opportunity.LastSyncedUtc, stoppingToken);
                    logger.LogInformation("Generated AI profile for opportunity {OpportunityId}.", opportunity.Id);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (AiUsageUnavailableException exception)
                {
                    logger.LogWarning("Opportunity profiling deferred: {Reason}", exception.Message);
                    afterOpportunityId = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "AI profile generation or persistence failed for opportunity {OpportunityId}.", opportunity.Id);
                }
            }
        }
    }

    private static AiOpportunityProfile ToEntity(Guid opportunityId, AiOpportunityProfileResult profile) => new(
        opportunityId,
        profile.Summary,
        JsonSerializer.Serialize(profile.Keywords),
        JsonSerializer.Serialize(profile.RequiredCapabilities),
        JsonSerializer.Serialize(profile.RecommendedBusinessTypes),
        profile.ComplexityScore,
        profile.EstimatedContractSizeCategory);
}
