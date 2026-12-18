using System.Security.Cryptography;
using System.Net;
using AiUsage;
using ContractRecompetes;
using GovernmentDataAiWorker.Models.ContractRecompetes;
using GovernmentDataAiWorker.Services;
using Microsoft.Extensions.Options;

namespace GovernmentDataAiWorker;

public sealed class ContractRecompeteWorker(
    ContractRecompeteQueue queue,
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<WorkerOptions> options,
    ILogger<ContractRecompeteWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var model = RecompeteVersion.Model(configuration);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.PollIntervalSeconds));
        do
        {
            RecompeteClaim? claim = null;
            try
            {
                claim = await queue.ClaimAsync(model, stoppingToken);
                if (claim is null) continue;
                var facts = await queue.GetFactsAsync(claim.AwardId, stoppingToken);
                if (facts is null || !CryptographicOperations.FixedTimeEquals(claim.SourceHash, facts.SourceHash))
                {
                    await queue.ReleaseAsync(claim, false, true, stoppingToken);
                    logger.LogInformation("Contract award {AwardId} changed before recompete analysis.", claim.AwardId);
                    continue;
                }

                var award = new AiContractAwardRecord(
                    facts.Id, facts.ContractId, facts.Piid, facts.ReferencedIdvPiid, facts.AwardType,
                    facts.ContractType, facts.SolicitationId, facts.VendorName, facts.AwardeeName,
                    facts.AwardingAgency, facts.AwardAmount, facts.PotentialValue, facts.BaseAndAllOptionsValue,
                    facts.DateSigned, facts.EffectiveDate, facts.CurrentCompletionDate, facts.UltimateCompletionDate,
                    facts.NaicsCode, facts.SetAsideType, facts.LastSyncedUtc);
                await using var scope = scopeFactory.CreateAsyncScope();
                var analysis = await scope.ServiceProvider.GetRequiredService<IContractRecompeteAiService>()
                    .GenerateRecompeteAsync(award, stoppingToken);
                var result = new RecompeteResult(
                    ContractRecompeteAiService.ParseDate(analysis.EstimatedRecompeteDate, nameof(analysis.EstimatedRecompeteDate)),
                    analysis.ConfidenceScore,
                    ContractRecompeteAiService.ParseDate(analysis.RecommendedPreparationDate, nameof(analysis.RecommendedPreparationDate)));
                if (await queue.CompleteAsync(claim, result, stoppingToken))
                    logger.LogInformation("Generated recompete analysis for contract award {AwardId}.", claim.AwardId);
                else
                    logger.LogInformation("Discarded stale or expired recompete analysis for contract award {AwardId}.", claim.AwardId);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (AiUsageUnavailableException exception)
            {
                logger.LogInformation("Recompete analysis deferred: {Reason}", exception.Message);
                if (claim is not null) await ReleaseAsync(claim, true, stoppingToken);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
            {
                logger.LogWarning("Recompete analysis deferred because Azure OpenAI is rate limited.");
                if (claim is not null) await ReleaseAsync(claim, true, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Recompete analysis failed for contract award {AwardId}.", claim?.AwardId);
                if (claim is not null) await ReleaseAsync(claim, false, stoppingToken);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ReleaseAsync(RecompeteClaim claim, bool deferred, CancellationToken ct)
    {
        try { await queue.ReleaseAsync(claim, deferred, false, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to update the recompete lease for contract award {AwardId}.", claim.AwardId);
        }
    }
}
