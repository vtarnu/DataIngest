using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/admin/companies")]
[Authorize(Policy = "AssistantAccess")]
[Authorize(Policy = "AssistantAdmin")]
public sealed class AdminCompaniesController(AdminCompanyRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminCompanySummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AdminCompanySummary>>> List(
        [FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        if (query?.Length > 100)
        {
            return BadRequest(new ProblemDetails { Title = "Company search is too long", Detail = "Search text must be 100 characters or fewer." });
        }

        return Ok(await repository.GetAllAsync(query, cancellationToken));
    }
}
