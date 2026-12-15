namespace GovernmentDataAiWorker.Models.OpportunityScores;

public sealed record CompanyProfileOpportunityScore(
    Guid Id,
    Guid CompanyProfileId,
    Guid OpportunityId,
    decimal Score,
    string Recommendation,
    string ReasoningJson,
    DateTime CompanyProfileUpdatedAt,
    DateTime? GovernmentProfileGeneratedUtc,
    DateTime? OpportunityProfileGeneratedUtc,
    DateTime? OpportunityLastSyncedUtc);
