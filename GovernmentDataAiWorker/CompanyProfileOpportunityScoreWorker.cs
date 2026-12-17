using System.Text.Json;
using System.Net;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.OpportunityScores;
using GovernmentDataAiWorker.Services;

namespace GovernmentDataAiWorker;

public sealed class CompanyProfileOpportunityScoreWorker(
    OpportunityScoreRepository repository,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<CompanyProfileOpportunityScoreWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        Guid? afterCompanyProfileId = null;
        Guid? afterOpportunityId = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<CompanyProfileOpportunityScoreInput> inputs;
            try
            {
                inputs = await repository.GetPendingForProfilesAsync(
                    afterCompanyProfileId, afterOpportunityId, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read pending company-profile opportunity scores; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterCompanyProfileId = null;
                afterOpportunityId = null;
                continue;
            }

            if (inputs.Count == 0)
            {
                afterCompanyProfileId = null;
                afterOpportunityId = null;
                await timer.WaitForNextTickAsync(stoppingToken);
                continue;
            }

            foreach (var input in inputs)
            {
                afterCompanyProfileId = input.CompanyProfileId;
                afterOpportunityId = input.OpportunityId;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<IOpportunityScoringService>();
                    var result = await aiService.GenerateScoreAsync(input, stoppingToken);
                    var reasoning = JsonSerializer.Serialize(new
                    {
                        result.Rationale,
                        result.MatchingCapabilities,
                        result.SupportingEvidence,
                        result.Risks,
                        capabilitySource = "user-provided",
                        governmentEvidenceAvailable = input.GovernmentSourceAwardCount is > 0,
                        governmentSourceAwardCount = input.GovernmentSourceAwardCount
                    });
                    var score = new CompanyProfileOpportunityScore(
                        Guid.NewGuid(),
                        input.CompanyProfileId,
                        input.OpportunityId,
                        result.Score,
                        result.Recommendation,
                        reasoning,
                        input.CompanyProfileUpdatedAt,
                        input.GovernmentProfileGeneratedUtc,
                        input.OpportunityProfileGeneratedUtc,
                        input.OpportunityLastSyncedUtc);
                    await repository.SaveForProfileAsync(score, stoppingToken);
                    logger.LogInformation(
                        "Generated AI opportunity score for company profile {CompanyProfileId} and opportunity {OpportunityId}: {Score} ({Recommendation}).",
                        input.CompanyProfileId,
                        input.OpportunityId,
                        result.Score,
                        result.Recommendation);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    logger.LogWarning("Azure OpenAI is rate limited; pausing company-profile scoring before retrying pending records.");
                    afterCompanyProfileId = null;
                    afterOpportunityId = null;
                    await timer.WaitForNextTickAsync(stoppingToken);
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Opportunity score generation or persistence failed for company profile {CompanyProfileId} and opportunity {OpportunityId}.",
                        input.CompanyProfileId,
                        input.OpportunityId);
                }
            }
        }
    }
}
