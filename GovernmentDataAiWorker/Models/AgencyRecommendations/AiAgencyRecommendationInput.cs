namespace GovernmentDataAiWorker.Models.AgencyRecommendations;

public sealed record AiAgencyRecommendationInput(
    Guid CompanyId,
    string AgencyName,
    string? ExecutiveSummary,
    string? CoreCapabilitiesJson,
    string? IndustryKeywordsJson,
    string? PreferredAgenciesJson,
    string? PreferredNaicsJson,
    string AgencyContextJson,
    DateTime? CompanyProfileGeneratedUtc,
    DateTime? SourceLastSyncedUtc,
    byte[] SourceInputHash,
    string PromptVersion,
    string ModelVersion);
