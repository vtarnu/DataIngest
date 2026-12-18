namespace GovernmentDataAiWorker.Models.CompanyProfiles;

public sealed record AiCompanyProfileInput(
    string CompanyUei,
    string CompanyName,
    string CompanyEvidenceJson,
    long SourceAwardCount,
    DateTime? SourceLastSyncedUtc,
    byte[] SourceEvidenceHash,
    string PromptVersion,
    string ModelVersion);
