using System.Security.Cryptography;
using ContractSummaries;
using GovernmentDataAiWorker.Services;
using Microsoft.Extensions.Options;
using AiUsage;
using System.Net;

namespace GovernmentDataAiWorker;

public sealed class ContractSummaryWorker(
    ContractSummaryRepository repository,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<WorkerOptions> options,
    ILogger<ContractSummaryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var model = ContractSummaryVersion.Model(configuration);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds));
        do
        {
            SummaryClaim? claim = null;
            try
            {
                claim = await repository.ClaimAsync(model, stoppingToken);
                if (claim is null) continue;
                var facts = await repository.GetAwardAsync(claim.Source, claim.AwardId, stoppingToken);
                if (facts is null || !CryptographicOperations.FixedTimeEquals(claim.SourceHash, ContractSummaryVersion.Hash(facts)))
                {
                    await repository.FailAsync(claim, true, stoppingToken);
                    logger.LogInformation("Contract award {AwardId} changed before summary generation.", claim.AwardId);
                    continue;
                }

                await using var scope = scopeFactory.CreateAsyncScope();
                if (facts.Source == "usaspending"
                    && !await scope.ServiceProvider.GetRequiredService<UsaSpendingContractVerifier>()
                        .IsContractAsync(facts, stoppingToken))
                {
                    await repository.FailAsync(claim, true, stoppingToken);
                    logger.LogWarning("USAspending award {AwardId} could not be verified as a contract.", claim.AwardId);
                    continue;
                }

                var summary = await scope.ServiceProvider.GetRequiredService<ContractSummaryAiService>()
                    .GenerateAsync(facts, stoppingToken);
                if (await repository.CompleteAsync(claim, summary, stoppingToken))
                    logger.LogInformation("Generated contract summary for award {AwardId}.", claim.AwardId);
                else
                    logger.LogInformation("Discarded a stale or expired contract summary for award {AwardId}.", claim.AwardId);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (AiUsageUnavailableException exception)
            {
                logger.LogInformation("Contract summary generation deferred: {Reason}", exception.Message);
                if (claim is not null) await DeferAsync(claim, stoppingToken);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
            {
                logger.LogWarning("Contract summary generation deferred because Azure OpenAI is rate limited.");
                if (claim is not null) await DeferAsync(claim, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Contract summary processing failed for award {AwardId}.", claim?.AwardId);
                if (claim is not null)
                {
                    try { await repository.FailAsync(claim, false, stoppingToken); }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                    catch (Exception failureException)
                    {
                        logger.LogError(failureException, "Unable to update the failed summary lease for award {AwardId}.", claim.AwardId);
                    }
                }
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task DeferAsync(SummaryClaim claim, CancellationToken ct)
    {
        try { await repository.DeferAsync(claim, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to defer the summary lease for award {AwardId}.", claim.AwardId);
        }
    }
}
