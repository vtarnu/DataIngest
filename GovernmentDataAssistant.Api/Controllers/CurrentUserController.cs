using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "AssistantAccess")]
public sealed class CurrentUserController(
    AuthenticatedUserService authenticatedUserService,
    UserCompanyRepository repository,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<UserSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserSummaryResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var identity = ExternalUserIdentity.FromPrincipal(User);
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (identity is null || userId is null)
        {
            return Forbid();
        }

        var companyProfiles = await repository.GetCompanyProfilesAsync(userId.Value, cancellationToken);
        return Ok(new UserSummaryResponse(
            userId.Value,
            identity.Email,
            identity.EmailVerified,
            await repository.GetUserCreatedAtAsync(userId.Value, cancellationToken),
            companyProfiles,
            RoleAuthorization.HasRole(
                User,
                configuration["Authentication:AdminRoleClaim"] ?? "roles",
                configuration["Authentication:AdminRoleName"] ?? "admin")));
    }
}
