using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models;
using GovernmentDataAssistant.Api.Models.Email;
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
    IAiDigestEmailSender emailSender,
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

        var preference = await subscriptionRepository.GetAsync(userId.Value, companyProfileId, cancellationToken);
        if (preference is null)
        {
            return NotFound();
        }

        return Ok(ToResponse(preference, identity));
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

        var preference = await subscriptionRepository.SetAsync(
            userId.Value, companyProfileId, request.Enabled, request.IncludeGrants, cancellationToken);
        return Ok(ToResponse(preference, identity));
    }

    [HttpPost("{companyProfileId:guid}/send-now")]
    [ProducesResponseType<EmailDigestSendResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<EmailDigestSendResponse>> SendNow(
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

        if (!emailDigestOptions.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails { Title = "Email delivery is not configured" });
        }

        if (!identity.EmailVerified || string.IsNullOrWhiteSpace(identity.Email))
        {
            return Conflict(new ProblemDetails
            {
                Title = "A verified email address is required",
                Detail = "Verify an email address with your identity provider before sending a digest."
            });
        }

        var preference = await subscriptionRepository.GetAsync(userId.Value, companyProfileId, cancellationToken);
        if (preference is null)
        {
            return NotFound();
        }

        if (!preference.Enabled)
        {
            return Conflict(new ProblemDetails { Title = "The email digest subscription is disabled" });
        }

        var deliveries = await subscriptionRepository.ClaimForSendNowAsync(
            userId.Value,
            companyProfileId,
            cancellationToken);
        var delivery = deliveries.SingleOrDefault();
        if (delivery is null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "The digest is not currently eligible to send",
                Detail = "There may be no new completed analysis, or the subscription may still be within its send cooldown."
            });
        }

        await emailSender.SendDailyDigestAsync(
            delivery.RecipientEmail,
            delivery.CompanyName,
            delivery.Opportunities,
            cancellationToken);
        await subscriptionRepository.MarkSentAsync(delivery, cancellationToken);

        return Ok(new EmailDigestSendResponse("Submitted"));
    }

    private EmailSubscriptionResponse ToResponse(EmailSubscriptionPreference preference, ExternalUserIdentity identity) =>
        new(preference.Enabled, preference.IncludeGrants, identity.Email, identity.EmailVerified, emailDigestOptions.IsConfigured);
}
