namespace GovernmentDataAiWorker.Models.OpportunityScores;

public sealed record AIOpportunityScore(
    Guid Id,
    Guid CompanyId,
    Guid OpportunityId,
    decimal Score,
    string Recommendation,
    string ReasoningJson,
    DateTime? CompanyProfileGeneratedUtc,
    DateTime? OpportunityProfileGeneratedUtc,
    DateTime? OpportunityLastSyncedUtc);
