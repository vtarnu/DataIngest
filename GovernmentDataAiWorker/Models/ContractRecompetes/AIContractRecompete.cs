namespace GovernmentDataAiWorker.Models.ContractRecompetes;

public sealed record AiContractRecompete(
    Guid Id,
    Guid ContractAwardId,
    string? IncumbentVendor,
    DateOnly? EstimatedRecompeteDate,
    decimal ConfidenceScore,
    DateOnly? RecommendedPreparationDate,
    DateTime? SourceLastSyncedUtc);
