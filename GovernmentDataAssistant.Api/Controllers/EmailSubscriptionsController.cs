using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/email-subscriptions")]
[Authorize(Policy = "AssistantAccess")]
public sealed class EmailSubscriptionsController(
    AuthenticatedUserService authenticatedUserService,
    UserCompanyRepository userCompanyRepository,
    EmailSubscriptionRepository subscriptionRepository,
    EmailDigestOptions emailDigestOptions) : ControllerBase
{
    [HttpGet("{companyProfileId:guid}")]
    [ProducesResponseType<EmailSubscriptionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmailSubscriptionResponse>> Get(
        Guid companyProfileId,
        CancellationToken cancellationToken)
    {
        var identity = ExternalUserIdentity.FromPrincipal(User);
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (identity is null || userId is null)
        {
            return Forbid();
        }

        var profile = await userCompanyRepository.GetCompanyProfileAsync(userId.Value, companyProfileId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        var enabled = await subscriptionRepository.GetEnabledAsync(userId.Value, companyProfileId, cancellationToken);
        if (enabled is null)
        {
            return NotFound();
        }

        return Ok(ToResponse(enabled.Value, identity));
    }

    [HttpPut("{companyProfileId:guid}")]
    [ProducesResponseType<EmailSubscriptionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<EmailSubscriptionResponse>> Set(
        Guid companyProfileId,
        [FromBody] EmailSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        var identity = ExternalUserIdentity.FromPrincipal(User);
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (identity is null || userId is null)
        {
            return Forbid();
        }

        var profile = await userCompanyRepository.GetCompanyProfileAsync(userId.Value, companyProfileId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        if (request.Enabled && !emailDigestOptions.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails { Title = "Email delivery is not configured" });
        }

        if (request.Enabled && (!identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email)))
        {
            return Conflict(new ProblemDetails
            {
                Title = "A verified email address is required",
                Detail = "Verify an email address with your identity provider before enabling daily digests."
            });
        }

        var enabled = await subscriptionRepository.SetEnabledAsync(
            userId.Value, companyProfileId, request.Enabled, cancellationToken);
        return Ok(ToResponse(enabled, identity));
    }

    private EmailSubscriptionResponse ToResponse(bool enabled, ExternalUserIdentity identity) =>
        new(enabled, identity.Email, identity.EmailVerified, emailDigestOptions.IsConfigured);
}
