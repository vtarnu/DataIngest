using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/opportunities")]
[Authorize(Policy = "AssistantAccess")]
[EnableRateLimiting("assistant")]
public sealed class OpportunitiesController(
    UserCompanyRepository users,
    AuthenticatedUserService authenticatedUser,
    IOpportunitySearchService search) : ControllerBase
{
    /// <summary>Search open opportunity facts without using an AI request.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OpportunitySearchResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OpportunitySearchResponse>>> Search(
        [FromQuery] Guid companyProfileId, [FromQuery] string? query, CancellationToken cancellationToken)
    {
        if (companyProfileId == Guid.Empty || query?.Length > 400)
            return BadRequest(new ProblemDetails { Title = "A valid company profile and query of at most 400 characters are required." });
        var userId = await authenticatedUser.EnsureUserAsync(User, cancellationToken);
        if (userId is null) return Forbid();
        var profile = await users.GetCompanyProfileAsync(userId.Value, companyProfileId, cancellationToken);
        if (profile is null) return NotFound(new ProblemDetails { Title = "Company profile not found" });
        return Ok(await search.SearchAsync(profile.AICompanyProfileId, profile.Id,
            string.IsNullOrWhiteSpace(query) ? null : query.Trim(), cancellationToken));
    }
}
