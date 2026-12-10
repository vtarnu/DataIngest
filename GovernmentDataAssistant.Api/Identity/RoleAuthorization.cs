using System.Security.Claims;

namespace GovernmentDataAssistant.Api.Identity;

public static class RoleAuthorization
{
    public static bool HasRole(ClaimsPrincipal principal, string roleClaim, string roleName) =>
        principal.FindAll(roleClaim).Any(claim => string.Equals(claim.Value, roleName, StringComparison.Ordinal));
}
