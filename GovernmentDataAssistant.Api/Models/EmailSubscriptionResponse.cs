namespace GovernmentDataAssistant.Api.Models;

public sealed record EmailSubscriptionResponse(
    bool Enabled,
    bool IncludeGrants,
    string? Email,
    bool EmailVerified,
    bool DeliveryConfigured);
