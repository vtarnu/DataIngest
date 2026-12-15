using GovernmentDataAssistant.Api.Assistant;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models;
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

        var answer = await agent.AnswerAsync(
            question, companyId, authorizedCompanyProfileId, hasDeclaredCapabilities, isAdmin, cancellationToken);
        return Ok(new AskResponse(answer));
    }
}
