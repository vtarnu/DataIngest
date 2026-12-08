namespace GovernmentDataAiWorker.Models.OpportunityEmbeddings;

public sealed record AiOpportunityEmbeddingResult(
    string EmbeddingVersion,
    IReadOnlyList<float> Vector);
