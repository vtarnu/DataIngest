namespace GovernmentDataAssistant.Api.Models;

public sealed record EmailSubscriptionResponse(
    bool Enabled,
    string? Email,
    bool EmailVerified,
    bool DeliveryConfigured);
