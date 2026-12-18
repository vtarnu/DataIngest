namespace GovernmentDataAiWorker.Models.CompanyProfiles;

public sealed record AiCompanyProfile(
    string CompanyUei,
    string CompanyName,
    string ExecutiveSummary,
    string CoreCapabilitiesJson,
    string IndustryKeywordsJson,
    string PreferredAgenciesJson,
    string PreferredNaicsJson,
    long SourceAwardCount,
    DateTime? SourceLastSyncedUtc,
    byte[] SourceEvidenceHash,
    string PromptVersion,
    string ModelVersion);
