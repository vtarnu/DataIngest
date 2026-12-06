namespace GovernmentDataAiWorker.Models.AgencyRecommendations;

public sealed record AgencyRecommendationInput(
    Guid CompanyId,
    string AgencyName,
    string? ExecutiveSummary,
    string? CoreCapabilitiesJson,
    string? IndustryKeywordsJson,
    string? PreferredAgenciesJson,
    string? PreferredNaicsJson,
    string AgencyContextJson,
    DateTime? CompanyProfileGeneratedUtc,
    DateTime? SourceLastSyncedUtc);
