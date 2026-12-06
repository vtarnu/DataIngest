namespace GovernmentDataAiWorker.Models.CompanyProfiles;

public sealed record AICompanyProfile(
    string CompanyUei,
    string CompanyName,
    string ExecutiveSummary,
    string CoreCapabilitiesJson,
    string IndustryKeywordsJson,
    string PreferredAgenciesJson,
    string PreferredNaicsJson,
    long SourceAwardCount,
    DateTime? SourceLastSyncedUtc);
