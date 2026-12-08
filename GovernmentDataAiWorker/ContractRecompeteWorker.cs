using System.Globalization;
using Microsoft.Extensions.Options;
using GovernmentDataAiWorker.Models.ContractRecompetes;
using GovernmentDataAiWorker.Services;

namespace GovernmentDataAiWorker;

public sealed class ContractRecompeteWorker(
    ContractRecompeteRepository repository,
    IServiceScopeFactory scopeFactory,
    IOptions<WorkerOptions> options,
    ILogger<ContractRecompeteWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        Guid? afterContractAwardId = null;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            IReadOnlyList<AiContractAwardRecord> contracts;
            try
            {
                contracts = await repository.GetPendingAsync(
                    afterContractAwardId, settings.BatchSize, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unable to read contract awards for recompete analysis; retrying after the poll interval.");
                await timer.WaitForNextTickAsync(stoppingToken);
                afterContractAwardId = null;
                continue;
            }

            if (contracts.Count == 0)
            {
                afterContractAwardId = null;
                await timer.WaitForNextTickAsync(stoppingToken);
                continue;
            }

            foreach (var contract in contracts)
            {
                afterContractAwardId = contract.Id;
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<IContractRecompeteAiService>();
                    var result = await aiService.GenerateRecompeteAsync(contract, stoppingToken);
                    var recompete = new AiContractRecompete(
                        Guid.NewGuid(),
                        contract.Id,
                        contract.VendorName ?? contract.AwardeeName,
                        ContractRecompeteAiService.ParseDate(result.EstimatedRecompeteDate, nameof(result.EstimatedRecompeteDate)),
                        result.ConfidenceScore,
                        ContractRecompeteAiService.ParseDate(result.RecommendedPreparationDate, nameof(result.RecommendedPreparationDate)),
                        contract.LastSyncedUtc);
                    await repository.SaveAsync(recompete, stoppingToken);
                    logger.LogInformation(
                        "Generated recompete estimate for contract award {ContractAwardId} with confidence {ConfidenceScore}.",
                        contract.Id,
                        result.ConfidenceScore.ToString("F2", CultureInfo.InvariantCulture));
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Recompete analysis or persistence failed for contract award {ContractAwardId}.", contract.Id);
                }
            }
        }
    }
}
