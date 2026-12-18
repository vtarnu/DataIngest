using System.Text.Json;
using System.Net;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.OpportunityScores;
using GovernmentDataAiWorker.Services;
using AiUsage;

namespace GovernmentDataAiWorker;

public sealed class OpportunityScoreWorker(
    OpportunityScoreRepository repository,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<OpportunityScoreWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        Guid? afterCompanyId = null;
        Guid? afterOpportunityId = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiOpportunityScoreInput> inputs;
            try
            {
                inputs = await repository.GetPendingAsync(
                    afterCompanyId, afterOpportunityId, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read pending AI opportunity scores; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterCompanyId = null;
                afterOpportunityId = null;
                continue;
            }

            if (inputs.Count == 0)
            {
                afterCompanyId = null;
                afterOpportunityId = null;
                await timer.WaitForNextTickAsync(stoppingToken);
                continue;
            }

            foreach (var input in inputs)
            {
                afterCompanyId = input.CompanyId;
                afterOpportunityId = input.OpportunityId;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<IOpportunityScoringService>();
                    var result = await aiService.GenerateScoreAsync(input, stoppingToken);
                    var score = new AiOpportunityScore(
                        Guid.NewGuid(),
                        input.CompanyId,
                        input.OpportunityId,
                        result.Score,
                        result.Recommendation,
                        JsonSerializer.Serialize(new
                        {
                            result.Rationale,
                            result.MatchingCapabilities,
                            result.SupportingEvidence,
                            result.Risks
                        }),
                        input.CompanyProfileGeneratedUtc,
                        input.OpportunityProfileGeneratedUtc,
                        input.OpportunityLastSyncedUtc);
                    await repository.SaveAsync(score, stoppingToken);
                    logger.LogInformation(
                        "Generated AI opportunity score for company {CompanyId} and opportunity {OpportunityId}: {Score} ({Recommendation}).",
                        input.CompanyId,
                        input.OpportunityId,
                        result.Score,
                        result.Recommendation);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (AiUsageUnavailableException exception)
                {
                    logger.LogWarning("Opportunity scoring deferred: {Reason}", exception.Message);
                    afterCompanyId = null;
                    afterOpportunityId = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (SqlException exception) when (exception.Number == 50047)
                {
                    logger.LogInformation(
                        "Company profile changed while scoring company {CompanyId} and opportunity {OpportunityId}; discarding the current batch and retrying with fresh profile data.",
                        input.CompanyId,
                        input.OpportunityId);
                    afterCompanyId = null;
                    afterOpportunityId = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    logger.LogWarning("Azure OpenAI is rate limited; pausing opportunity scoring before retrying pending records.");
                    afterCompanyId = null;
                    afterOpportunityId = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Opportunity score generation or persistence failed for company {CompanyId} and opportunity {OpportunityId}.",
                        input.CompanyId,
                        input.OpportunityId);
                }
            }
        }
    }
}
