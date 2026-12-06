namespace GovernmentDataAiWorker.Models.OpportunityEmbeddings;

public sealed record AIOpportunityEmbedding(
    Guid OpportunityId,
    string EmbeddingVersion,
    string EmbeddingJson,
    DateTime? SourceLastSyncedUtc);
