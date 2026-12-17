using System.Security.Cryptography;
using ContractSummaries;
using GovernmentDataAiWorker.Services;
using Microsoft.Extensions.Options;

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
}
