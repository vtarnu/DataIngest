namespace GovernmentDataAiWorker.Models.CompanyProfiles;

public sealed record CompanyProfileInput(
    string CompanyUei,
    string CompanyName,
    string CompanyEvidenceJson,
    long SourceAwardCount,
    DateTime? SourceLastSyncedUtc);
