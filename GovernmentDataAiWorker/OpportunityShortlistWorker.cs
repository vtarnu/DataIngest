using System.Net;
using System.Text.Json;
using AiUsage;
using GovernmentDataAiWorker.Models.OpportunityProfiles;
using GovernmentDataAiWorker.Services;
using Microsoft.Extensions.Options;

namespace GovernmentDataAiWorker;

public sealed class OpportunityShortlistWorker(
    OpportunityShortlistRepository repository,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<WorkerOptions> options,
    ILogger<OpportunityShortlistWorker> logger,
    bool onDemandOnly = false) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var versions = ShortlistVersions.FromConfiguration(configuration);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds));
        var schedule = !onDemandOnly;
        while (!stoppingToken.IsCancellationRequested)
        {
            ShortlistClaim? claim = null;
            try
            {
                if (schedule)
                {
                    await repository.ScheduleAsync(versions, stoppingToken);
                    schedule = false;
                }
                claim = await repository.ClaimAsync(versions, stoppingToken, onDemandOnly);
                if (claim is null)
                {
                    await timer.WaitForNextTickAsync(stoppingToken);
                    schedule = !onDemandOnly;
                    continue;
                }

                var opportunityLock = await repository.TryLockOpportunityAsync(claim.OpportunityId, stoppingToken);
                if (opportunityLock is null)
                {
                    await repository.ReleaseAsync(claim, true, false, stoppingToken);
                    await timer.WaitForNextTickAsync(stoppingToken);
                    continue;
                }

                await using (opportunityLock)
                {
                    var work = await repository.GetWorkAsync(claim, versions, stoppingToken);
                    if (work is null)
                    {
                        await repository.ReleaseAsync(claim, false, true, stoppingToken);
                        continue;
                    }

                    await using var scope = scopeFactory.CreateAsyncScope();
                    if (work.Profile is null)
                    {
                        var generated = await scope.ServiceProvider.GetRequiredService<IOpportunityProfileService>()
                            .GenerateProfileAsync(work.Opportunity, stoppingToken);
                        var profile = new AiOpportunityProfile(
                            claim.OpportunityId, generated.Summary, JsonSerializer.Serialize(generated.Keywords),
                            JsonSerializer.Serialize(generated.RequiredCapabilities),
                            JsonSerializer.Serialize(generated.RecommendedBusinessTypes),
                            generated.ComplexityScore, generated.EstimatedContractSizeCategory);
                        if (!await repository.SaveProfileAsync(claim, versions, profile, stoppingToken))
                        {
                            await repository.ReleaseAsync(claim, false, true, stoppingToken);
                            continue;
                        }
                    }

                    if (!work.HasEmbedding)
                    {
                        var embedding = await scope.ServiceProvider.GetRequiredService<IOpportunityEmbeddingService>()
                            .GenerateEmbeddingAsync(work.Opportunity, stoppingToken);
                        if (!await repository.SaveEmbeddingAsync(claim, embedding, stoppingToken))
                        {
                            await repository.ReleaseAsync(claim, false, true, stoppingToken);
                            continue;
                        }
                    }
                }

                var current = await repository.GetWorkAsync(claim, versions, stoppingToken);
                if (current?.Profile is null || current.ProfileGeneratedUtc is null)
                {
                    await repository.ReleaseAsync(claim, false, true, stoppingToken);
                    continue;
                }
                await using var scoreScope = scopeFactory.CreateAsyncScope();
                var score = await scoreScope.ServiceProvider.GetRequiredService<IOpportunityScoringService>()
                    .GenerateScoreAsync(current.ScoreInput, stoppingToken);
                if (!await repository.SaveScoreAsync(claim, versions, current, score, stoppingToken))
                {
                    await repository.ReleaseAsync(claim, false, true, stoppingToken);
                    logger.LogInformation("Discarded a stale opportunity score for profile {CompanyProfileId}.", claim.CompanyProfileId);
                }
                else
                    logger.LogInformation("Generated a shortlisted opportunity score for profile {CompanyProfileId}.", claim.CompanyProfileId);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (AiUsageLimitException exception) when (exception.LimitReason == AiUsageLimitReason.Company)
            {
                logger.LogInformation("Shortlist scoring deferred: {Reason}", exception.Message);
                if (claim is not null) await ReleaseAsync(claim, true, stoppingToken);
            }
            catch (AiUsageUnavailableException exception)
            {
                logger.LogWarning("Shortlist processing deferred: {Reason}", exception.Message);
                if (claim is not null) await ReleaseAsync(claim, true, stoppingToken);
                await timer.WaitForNextTickAsync(stoppingToken);
                schedule = !onDemandOnly;
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
            {
                logger.LogWarning("Shortlist processing deferred because Azure OpenAI is rate limited.");
                if (claim is not null) await ReleaseAsync(claim, true, stoppingToken);
                await timer.WaitForNextTickAsync(stoppingToken);
                schedule = !onDemandOnly;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Shortlist processing failed for opportunity {OpportunityId}.", claim?.OpportunityId);
                if (claim is not null) await ReleaseAsync(claim, false, stoppingToken);
                else
                {
                    await timer.WaitForNextTickAsync(stoppingToken);
                    schedule = !onDemandOnly;
                }
            }
        }
    }

    private async Task ReleaseAsync(ShortlistClaim claim, bool deferred, CancellationToken ct)
    {
        try { await repository.ReleaseAsync(claim, deferred, false, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to update the shortlist lease for opportunity {OpportunityId}.", claim.OpportunityId);
        }
    }
}
