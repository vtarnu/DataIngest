using System.Text.Json;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.OpportunityEmbeddings;
using GovernmentDataAiWorker.Models.Shared;
using GovernmentDataAiWorker.Services;
using AiUsage;

namespace GovernmentDataAiWorker;

public sealed class OpportunityEmbeddingWorker(
    OpportunityEmbeddingRepository repository,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<WorkerOptions> options,
    ILogger<OpportunityEmbeddingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var embeddingVersion = configuration["AzureOpenAI:EmbeddingVersion"];
        if (string.IsNullOrWhiteSpace(embeddingVersion) || embeddingVersion.Length > 50)
        {
            throw new InvalidOperationException("Configure AzureOpenAI:EmbeddingVersion with the embedding model/version (1-50 characters).");
        }

        Guid? afterOpportunityId = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiOpportunityRecord> opportunities;
            try
            {
                opportunities = await repository.GetPendingAsync(
                    afterOpportunityId, settings.BatchSize, embeddingVersion, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read opportunities for embedding; retrying after the poll interval.");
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
                    var embeddingService = scope.ServiceProvider.GetRequiredService<IOpportunityEmbeddingService>();
                    var result = await embeddingService.GenerateEmbeddingAsync(opportunity, stoppingToken);
                    var embedding = new AiOpportunityEmbedding(
                        opportunity.Id,
                        result.EmbeddingVersion,
                        JsonSerializer.Serialize(result.Vector),
                        opportunity.LastSyncedUtc);
                    await repository.SaveAsync(embedding, stoppingToken);
                    logger.LogInformation(
                        "Generated {EmbeddingVersion} embedding for opportunity {OpportunityId} ({Dimensions} dimensions).",
                        result.EmbeddingVersion,
                        opportunity.Id,
                        result.Vector.Count);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (AiUsageUnavailableException exception)
                {
                    logger.LogWarning("Opportunity embedding deferred: {Reason}", exception.Message);
                    afterOpportunityId = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Embedding generation or persistence failed for opportunity {OpportunityId}.", opportunity.Id);
                }
            }
        }
    }
}
