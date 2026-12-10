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

            companyId = await userCompanyRepository.GetAiCompanyProfileIdAsync(
                userId.Value, companyProfileId, cancellationToken);
            if (companyId is null)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Company profile is not ready for AI assistance",
                    Detail = "Select a company profile you can access that is linked to an AI company profile. A verified SAM UEI may be required before the existing AI data can be associated."
                });
            }
        }

        var answer = await agent.AnswerAsync(question, companyId, isAdmin, cancellationToken);
        return Ok(new AskResponse(answer));
    }
}
