using GovernmentDataAiWorker.Models.ContractRecompetes;

namespace GovernmentDataAiWorker.Services;

public interface IContractRecompeteAiService
{
    Task<ContractRecompeteResult> GenerateRecompeteAsync(
        ContractAwardRecord contractAward,
        CancellationToken cancellationToken);
}
