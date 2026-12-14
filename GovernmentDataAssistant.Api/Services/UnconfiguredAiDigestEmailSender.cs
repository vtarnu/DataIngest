using GovernmentDataAssistant.Api.Models.Email;

namespace GovernmentDataAssistant.Api.Services;

internal sealed class UnconfiguredAiDigestEmailSender : IAiDigestEmailSender
{
    public Task SendDailyDigestAsync(
        string recipientEmail,
        string companyName,
        IReadOnlyList<AiDigestOpportunity> opportunities,
        CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Email delivery is not configured.");
}
