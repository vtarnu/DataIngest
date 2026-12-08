using GovernmentDataAiWorker.Models.OpportunityEmbeddings;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public interface IOpportunityEmbeddingService
{
    Task<AiOpportunityEmbeddingResult> GenerateEmbeddingAsync(
        AiOpportunityRecord opportunity,
        CancellationToken cancellationToken);
}
