namespace GovernmentDataAssistant.Api.Models.Users;

public sealed record SamEntityVerificationResponse(
    bool Found,
    Guid? SamEntityId,
    string Uei,
    string? LegalBusinessName,
    string? CageCode,
    string? RegistrationStatus,
    bool IsSAMRegistered,
    DateTime? LastVerifiedUtc);
