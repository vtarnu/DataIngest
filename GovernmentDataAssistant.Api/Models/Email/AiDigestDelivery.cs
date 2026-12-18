namespace GovernmentDataAssistant.Api.Models.Email;

public sealed record AiDigestDelivery(
    Guid SubscriptionId,
    string RecipientEmail,
    string CompanyName,
    IReadOnlyList<AiDigestOpportunity> Opportunities,
    long RequestVersion,
    Guid ClaimId);
