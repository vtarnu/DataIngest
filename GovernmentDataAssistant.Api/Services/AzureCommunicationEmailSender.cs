using System.Diagnostics;
using System.Globalization;
using System.Text;
using Azure;
using Azure.Communication.Email;
using GovernmentDataAssistant.Api.Models.Email;

namespace GovernmentDataAssistant.Api.Services;

public sealed class AzureCommunicationEmailSender(
    EmailClient client,
    EmailDigestOptions options,
    ILogger<AzureCommunicationEmailSender> logger) : IAiDigestEmailSender
{
    public async Task SendDailyDigestAsync(
        string recipientEmail,
        string companyName,
        IReadOnlyList<AiDigestOpportunity> opportunities,
        CancellationToken cancellationToken)
    {
        var safeCompanyName = CleanText(companyName);
        var content = new StringBuilder()
            .AppendLine($"Daily opportunity digest for {safeCompanyName}")
            .AppendLine()
            .AppendLine("Your requested company analysis has completed. Open the assistant to review its available results.")
            .AppendLine("These are current opportunity matches scored in your latest requested company analysis.")
            .AppendLine();

        if (opportunities.Count == 0)
        {
            content.AppendLine("There are no current opportunity scores from this analysis to report.");
        }
        else
        {
            if (opportunities.Any(opportunity => opportunity.OpportunityKind == "GRANT"))
            {
                content.AppendLine("This product uses the Grants.gov API but is not endorsed or certified by the U.S. Department of Health and Human Services.");
                content.AppendLine();
            }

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

                var opportunityLink = GetOpportunityLink(opportunity.UiLink, opportunity.OpportunityKind);
                if (opportunityLink is not null)
                {
                    content.AppendLine($"View on {(opportunity.OpportunityKind == "GRANT" ? "Grants.gov" : "SAM.gov")}: {opportunityLink.AbsoluteUri}");
                }

                content.AppendLine();
            }
        }

        content.AppendLine("Manage your email preferences in Government Data Assistant.");
        var email = new EmailMessage(
            options.SenderAddress!,
            recipientEmail,
            new EmailContent($"Daily opportunity digest for {safeCompanyName}")
            {
                PlainText = content.ToString()
            });

        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation(
            "Submitting daily AI digest through Azure Communication Services with {OpportunityCount} opportunity item(s).",
            opportunities.Count);
        EmailSendOperation operation;
        try
        {
            operation = await client.SendAsync(WaitUntil.Completed, email, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Azure Communication Services email submission was canceled after {ElapsedMilliseconds} ms.",
                stopwatch.ElapsedMilliseconds);
            throw;
        }
        catch (RequestFailedException exception)
        {
            logger.LogError(
                "Azure Communication Services email submission failed with HTTP status {Status} and error code {ErrorCode} after {ElapsedMilliseconds} ms.",
                exception.Status,
                exception.ErrorCode,
                stopwatch.ElapsedMilliseconds);
            throw new InvalidOperationException(
                $"Azure Communication Services email submission failed (HTTP status {exception.Status}, error code {exception.ErrorCode}).");
        }

        logger.LogInformation(
            "Azure Communication Services email operation completed with status {Status} after {ElapsedMilliseconds} ms.",
            operation.Value.Status,
            stopwatch.ElapsedMilliseconds);
        if (operation.Value.Status != EmailSendStatus.Succeeded)
        {
            throw new InvalidOperationException(
                $"Azure Communication Services email operation completed with status {operation.Value.Status}.");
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

    private static Uri? GetOpportunityLink(string? value, string? opportunityKind) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && string.IsNullOrEmpty(uri.UserInfo)
        && (opportunityKind == "GRANT"
            ? uri.Host.Equals("grants.gov", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".grants.gov", StringComparison.OrdinalIgnoreCase)
            : uri.Host.Equals("sam.gov", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".sam.gov", StringComparison.OrdinalIgnoreCase))
            ? uri
            : null;
}
