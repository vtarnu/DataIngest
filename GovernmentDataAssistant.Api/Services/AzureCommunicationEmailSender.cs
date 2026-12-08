using System.Globalization;
using System.Text;
using Azure;
using Azure.Communication.Email;
using GovernmentDataAssistant.Api.Models.Email;

namespace GovernmentDataAssistant.Api.Services;

public sealed class AzureCommunicationEmailSender(EmailClient client, EmailDigestOptions options) : IAiDigestEmailSender
{
    public async Task SendDailyDigestAsync(
        string recipientEmail,
        string companyName,
        IReadOnlyList<AiDigestOpportunity> opportunities,
        CancellationToken cancellationToken)
    {
        var safeCompanyName = CleanText(companyName);
        var content = new StringBuilder()
            .AppendLine($"Daily AI opportunity digest for {safeCompanyName}")
            .AppendLine()
            .AppendLine("These are the current opportunity matches produced by the AI worker for your company profile.")
            .AppendLine();

        if (opportunities.Count == 0)
        {
            content.AppendLine("There are no current scored opportunity matches to report today.");
        }
        else
        {
            foreach (var opportunity in opportunities)
            {
                content.AppendLine(CleanText(opportunity.Title) is { Length: > 0 } title ? title : "Untitled opportunity");
                if (!string.IsNullOrWhiteSpace(opportunity.Agency))
                {
                    content.AppendLine($"Agency: {CleanText(opportunity.Agency)}");
                }

                if (opportunity.FitScore is { } score)
                {
                    content.AppendLine($"AI fit score: {score.ToString("0.##", CultureInfo.InvariantCulture)}");
                }

                if (!string.IsNullOrWhiteSpace(opportunity.Recommendation))
                {
                    content.AppendLine($"Recommendation: {CleanText(opportunity.Recommendation)}");
                }

                if (opportunity.ResponseDeadline is { } deadline)
                {
                    content.AppendLine($"Response deadline (as listed): {deadline.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}");
                }

                var opportunityLink = GetSamOpportunityLink(opportunity.UiLink);
                if (opportunityLink is not null)
                {
                    content.AppendLine($"View on SAM.gov: {opportunityLink.AbsoluteUri}");
                }

                content.AppendLine();
            }
        }

        content.AppendLine("Manage your email preferences in Government Data Assistant.");
        var email = new EmailMessage(
            options.SenderAddress!,
            recipientEmail,
            new EmailContent($"Daily AI opportunity digest for {safeCompanyName}")
            {
                PlainText = content.ToString()
            });

        var operation = await client.SendAsync(WaitUntil.Completed, email, cancellationToken);
        if (operation.Value.Status != EmailSendStatus.Succeeded)
        {
            throw new InvalidOperationException($"Azure Communication Services did not complete email delivery (status: {operation.Value.Status}).");
        }
    }

    private static string CleanText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return new string(value.Select(character => char.IsControl(character) ? ' ' : character).ToArray());
    }

    private static Uri? GetSamOpportunityLink(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && string.IsNullOrEmpty(uri.UserInfo)
        && (uri.Host.Equals("sam.gov", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".sam.gov", StringComparison.OrdinalIgnoreCase))
            ? uri
            : null;
}
