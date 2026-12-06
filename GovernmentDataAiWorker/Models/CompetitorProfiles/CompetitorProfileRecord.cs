namespace GovernmentDataAiWorker.Models.CompetitorProfiles;

public sealed record CompetitorProfileRecord(
    string VendorName,
    string PrimaryNaicsJson,
    string TopAgenciesJson,
    decimal TotalObservedAwards,
    DateTime? SourceLastSyncedUtc);
