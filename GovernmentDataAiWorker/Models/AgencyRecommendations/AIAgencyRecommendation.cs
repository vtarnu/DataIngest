namespace GovernmentDataAiWorker.Models.AgencyRecommendations;

public sealed record AiAgencyRecommendation(
    Guid Id,
    Guid CompanyId,
    string AgencyName,
    int RecommendationScore,
    string RationaleJson,
    DateTime? CompanyProfileGeneratedUtc,
    DateTime? SourceLastSyncedUtc,
    byte[] SourceInputHash,
    string PromptVersion,
    string ModelVersion);
