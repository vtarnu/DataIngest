namespace GovernmentDataAiWorker.Models.ContractRecompetes;

public sealed record AIContractRecompete(
    Guid Id,
    Guid ContractAwardId,
    string? IncumbentVendor,
    DateOnly? EstimatedRecompeteDate,
    decimal ConfidenceScore,
    DateOnly? RecommendedPreparationDate,
    DateTime? SourceLastSyncedUtc);
