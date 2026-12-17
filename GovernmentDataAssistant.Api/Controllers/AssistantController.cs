using GovernmentDataAssistant.Api.Assistant;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/assistant")]
[Authorize(Policy = "AssistantAccess")]
[EnableRateLimiting("assistant")]
public sealed class AssistantController(
    UserCompanyRepository userCompanyRepository,
    AdminCompanyRepository adminCompanyRepository,
    AuthenticatedUserService authenticatedUserService,
    AssistantAgent agent,
    IContractSummaryService summaries,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("ask")]
    [ProducesResponseType<AskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AskResponse>> Ask(
        [FromBody] AskRequest request,
        CancellationToken cancellationToken)
    {
        var maximumCharacters = configuration.GetValue("Assistant:MaxQuestionCharacters", 4000);
        var question = request.Question.Trim();
        if (question.Length == 0 || question.Length > maximumCharacters)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid question",
                Detail = $"Question must contain between 1 and {maximumCharacters} characters."
            });
        }

        var adminRoleClaim = configuration["Authentication:AdminRoleClaim"] ?? "roles";
        var adminRoleName = configuration["Authentication:AdminRoleName"] ?? "admin";
        var isAdmin = RoleAuthorization.HasRole(User, adminRoleClaim, adminRoleName);
        if (request.CompanyProfileId == Guid.Empty || request.AdminCompanyId == Guid.Empty
            || (request.CompanyProfileId is not null && request.AdminCompanyId is not null))
        {
            return BadRequest(new ProblemDetails { Title = "Select one valid company context or ask a general question." });
        }

        Guid? companyId = null;
        Guid? authorizedCompanyProfileId = null;
        var hasDeclaredCapabilities = false;
        if (request.AdminCompanyId is { } adminCompanyId)
        {
            if (!isAdmin)
            {
                return Forbid();
            }

            companyId = await adminCompanyRepository.GetCompanyIdAsync(adminCompanyId, cancellationToken);
            if (companyId is null)
            {
                return NotFound(new ProblemDetails { Title = "AI company profile not found" });
            }
        }
        else if (request.CompanyProfileId is { } companyProfileId)
        {
            var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
            if (userId is null)
            {
                return Forbid();
            }

            var profile = await userCompanyRepository.GetCompanyProfileAsync(
                userId.Value, companyProfileId, cancellationToken);
            if (profile is null)
            {
                return NotFound(new ProblemDetails { Title = "Company profile not found" });
            }

            if (profile.AICompanyProfileId is null && string.IsNullOrWhiteSpace(profile.Capabilities))
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Company profile is not ready for matching",
                    Detail = "Add company capabilities or link a verified SAM.gov entity with government-award data before asking company-specific questions."
                });
            }

            companyId = profile.AICompanyProfileId;
            authorizedCompanyProfileId = profile.Id;
            hasDeclaredCapabilities = !string.IsNullOrWhiteSpace(profile.Capabilities);
        }

        if (question.StartsWith("/summarize ", StringComparison.OrdinalIgnoreCase))
        {
            var parts = question.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length != 3 || parts[1].ToLowerInvariant() is not ("sam" or "usaspending")
                || parts[2].Length is < 3 or > 300)
                return BadRequest(new ProblemDetails { Title = "Use /summarize sam <award number> or /summarize usaspending <award number>." });
            var source = parts[1].ToLowerInvariant();
            var matches = await summaries.SearchAsync(source, parts[2], cancellationToken);
            var exactMatches = matches.Where(x => string.Equals(x.AwardNumber, parts[2], StringComparison.OrdinalIgnoreCase)).ToList();
            if (exactMatches.Count == 0)
                return NotFound(new ProblemDetails { Title = "No exact award number was found." });
            if (exactMatches.Count > 1)
                return Conflict(new ProblemDetails { Title = "Multiple records have that award number. Select the specific record in the Contract awards panel." });
            var award = exactMatches[0];
            var result = await summaries.RequestAsync(source, award.Id, cancellationToken);
            if (result == ContractSummaryRequestResult.NotFound) return NotFound();
            if (result == ContractSummaryRequestResult.Unverified)
                return UnprocessableEntity(new ProblemDetails { Title = "The USAspending award could not be verified as a contract." });
            if (result == ContractSummaryRequestResult.VerificationUnavailable)
                return StatusCode(StatusCodes.Status502BadGateway,
                    new ProblemDetails { Title = "USAspending verification is unavailable. Try again later." });
            if (result == ContractSummaryRequestResult.Changed)
                return Conflict(new ProblemDetails { Title = "The award changed during verification. Try again." });
            var current = await summaries.GetAsync(source, award.Id, cancellationToken);
            if (current is null) return NotFound();
            if (current.Summary.Status == "stale")
                return Conflict(new ProblemDetails { Title = "The award changed during the request. Try again." });
            if (current.Summary.Status == "failed")
                return Conflict(new ProblemDetails { Title = "Summary generation failed. Try again." });
            return Ok(new AskResponse(current.Summary.Status == "ready"
                ? $"AI-generated summary for {award.AwardNumber} ({source}): {current.Summary.Summary} Verify the summary against the source."
                : $"Summary requested for {award.AwardNumber} ({source}). Open the Contract awards panel to check its status and view the source facts."));
        }

        var answer = await agent.AnswerAsync(
            question, companyId, authorizedCompanyProfileId, hasDeclaredCapabilities, isAdmin, cancellationToken);
        return Ok(new AskResponse(answer));
    }
}
