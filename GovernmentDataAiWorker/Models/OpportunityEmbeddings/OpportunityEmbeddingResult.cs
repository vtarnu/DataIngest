namespace GovernmentDataAiWorker.Models.OpportunityEmbeddings;

public sealed record OpportunityEmbeddingResult(
    string EmbeddingVersion,
    IReadOnlyList<float> Vector);
