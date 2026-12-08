using GovernmentDataAiWorker.Models.ContractRecompetes;

namespace GovernmentDataAiWorker.Services;

public interface IContractRecompeteAiService
{
    Task<AiContractRecompeteResult> GenerateRecompeteAsync(
        AiContractAwardRecord contractAward,
        CancellationToken cancellationToken);
}
