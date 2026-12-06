namespace GovernmentDataAiWorker.Models.AgencyRecommendations;

public sealed record AIAgencyRecommendation(
    Guid Id,
    Guid CompanyId,
    string AgencyName,
    int RecommendationScore,
    string RationaleJson,
    DateTime? CompanyProfileGeneratedUtc,
    DateTime? SourceLastSyncedUtc);
