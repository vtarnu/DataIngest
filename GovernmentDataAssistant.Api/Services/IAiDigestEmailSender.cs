namespace GovernmentDataAssistant.Api.Services;

public interface IAiDigestEmailSender
{
    Task SendDailyDigestAsync(
        string recipientEmail,
        string companyName,
        IReadOnlyList<Models.Email.AiDigestOpportunity> opportunities,
        CancellationToken cancellationToken);
}
