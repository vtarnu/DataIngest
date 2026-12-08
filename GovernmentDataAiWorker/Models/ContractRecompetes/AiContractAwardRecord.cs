namespace GovernmentDataAiWorker.Models.ContractRecompetes;

public sealed record AiContractAwardRecord(
    Guid Id,
    string ContractId,
    string? Piid,
    string? ReferencedIdvPiid,
    string? AwardType,
    string? ContractType,
    string? SolicitationId,
    string? VendorName,
    string? AwardeeName,
    string? AwardingAgency,
    decimal? AwardAmount,
    decimal? PotentialValue,
    decimal? BaseAndAllOptionsValue,
    DateOnly? DateSigned,
    DateOnly? EffectiveDate,
    DateOnly? CurrentCompletionDate,
    DateOnly? UltimateCompletionDate,
    string? NaicsCode,
    string? SetAsideType,
    DateTime? LastSyncedUtc);
