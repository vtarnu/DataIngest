namespace GovernmentDataAssistant.Api.Models.Users;

public sealed record CompanyProfileResponse(
    Guid Id,
    string CompanyName,
    string? Website,
    string? Description,
    string? Capabilities,
    string? PrimaryNAICS,
    Guid? SamEntityId,
    string? SamUei,
    string? SamLegalBusinessName,
    string? SamRegistrationStatus,
    bool IsSAMRegistered,
    bool SamVerificationCurrent,
    DateTime? SamLastVerifiedUtc,
    Guid? AICompanyProfileId,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid CreatedByUserId,
    string MembershipRole);
