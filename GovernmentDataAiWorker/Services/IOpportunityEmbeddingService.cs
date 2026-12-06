using GovernmentDataAiWorker.Models.OpportunityEmbeddings;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public interface IOpportunityEmbeddingService
{
    Task<OpportunityEmbeddingResult> GenerateEmbeddingAsync(
        OpportunityRecord opportunity,
        CancellationToken cancellationToken);
}
