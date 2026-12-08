namespace GovernmentDataAiWorker.Models.CompetitorProfiles;

public sealed record AiCompetitorProfileRecord(
    string VendorName,
    string PrimaryNaicsJson,
    string TopAgenciesJson,
    decimal TotalObservedAwards,
    DateTime? SourceLastSyncedUtc);
