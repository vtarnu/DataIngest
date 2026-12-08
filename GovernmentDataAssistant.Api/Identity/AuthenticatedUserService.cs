using System.Security.Claims;
using GovernmentDataAssistant.Api.Data;

namespace GovernmentDataAssistant.Api.Identity;

public sealed class AuthenticatedUserService(UserCompanyRepository repository)
{
    public Task<Guid?> EnsureUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var identity = ExternalUserIdentity.FromPrincipal(principal);
        return identity is null
            ? Task.FromResult<Guid?>(null)
            : UpsertAsync(identity, cancellationToken);
    }

    private async Task<Guid?> UpsertAsync(ExternalUserIdentity identity, CancellationToken cancellationToken) =>
        await repository.UpsertUserAsync(
            identity.Issuer,
            identity.Subject,
            identity.Email,
            identity.EmailVerified,
            cancellationToken);
}
