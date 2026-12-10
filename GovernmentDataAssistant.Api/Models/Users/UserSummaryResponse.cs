namespace GovernmentDataAssistant.Api.Models.Users;

public sealed record UserSummaryResponse(
    Guid Id,
    string? Email,
    bool EmailVerified,
    DateTime CreatedAt,
    IReadOnlyList<CompanyProfileResponse> CompanyProfiles,
    bool IsAdmin);
