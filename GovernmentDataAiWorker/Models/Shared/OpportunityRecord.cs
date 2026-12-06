namespace GovernmentDataAiWorker.Models.Shared;

public sealed record OpportunityRecord(
    Guid Id,
    string? Title,
    string? Agency,
    string? NaicsCode,
    string? SetAsideCode,
    string? Description,
    DateTime? LastSyncedUtc);
