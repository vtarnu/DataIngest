namespace GovernmentDataAiWorker.Models.OpportunityEmbeddings;

public sealed record AiOpportunityEmbedding(
    Guid OpportunityId,
    string EmbeddingVersion,
    string EmbeddingJson,
    DateTime? SourceLastSyncedUtc);
