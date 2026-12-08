using GovernmentDataAssistant.Api.Assistant;
using GovernmentDataAssistant.Api.Data;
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
    AssistantDataRepository repository,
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

        var issuer = User.FindFirst("iss")?.Value;
        var subject = User.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject))
        {
            return Forbid();
        }

        var companyId = await repository.GetCompanyIdAsync(issuer, subject, cancellationToken);
        if (companyId is null)
        {
            return Forbid();
        }

        var answer = await agent.AnswerAsync(question, companyId.Value, cancellationToken);
        return Ok(new AskResponse(answer));
    }
}
