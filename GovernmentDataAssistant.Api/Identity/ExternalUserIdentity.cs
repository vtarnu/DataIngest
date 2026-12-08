using System.Security.Claims;

namespace GovernmentDataAssistant.Api.Identity;

public sealed record ExternalUserIdentity(string Issuer, string Subject, string? Email, bool EmailVerified)
{
    public static ExternalUserIdentity? FromPrincipal(ClaimsPrincipal principal)
    {
        var issuer = principal.FindFirst("iss")?.Value;
        var subject = principal.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject))
        {
            return null;
        }

        var email = principal.FindFirst("email")?.Value
            ?? principal.FindFirst("emails")?.Value
            ?? principal.FindFirst("preferred_username")?.Value;
        var verifiedValue = principal.FindFirst("email_verified")?.Value;
        var emailVerified = string.Equals(verifiedValue, "true", StringComparison.OrdinalIgnoreCase);
        return new ExternalUserIdentity(issuer, subject, string.IsNullOrWhiteSpace(email) ? null : email, emailVerified);
    }
}
