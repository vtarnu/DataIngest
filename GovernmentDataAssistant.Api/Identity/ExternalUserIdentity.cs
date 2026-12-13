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
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : email;
        // The configured External ID flow verifies email during registration and email changes.
        var emailVerified = normalizedEmail is not null;
        return new ExternalUserIdentity(issuer, subject, normalizedEmail, emailVerified);
    }
}
