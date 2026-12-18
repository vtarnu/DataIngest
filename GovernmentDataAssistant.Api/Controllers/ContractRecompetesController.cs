using ContractRecompetes;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/contract-recompetes")]
[Authorize(Policy = "AssistantAccess")]
[EnableRateLimiting("assistant")]
public sealed class ContractRecompetesController(IContractRecompeteService service) : ControllerBase
{
    /// <summary>Get the current state of a SAM contract award's recompete analysis.</summary>
    [HttpGet("awards/sam/{id:guid}")]
    [ProducesResponseType<RecompeteState>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecompeteState>> Get(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty) return NotFound();
        var state = await service.GetAsync(id, ct);
        return state is null ? NotFound() : Ok(state);
    }

    /// <summary>Explicitly request an analysis or reuse a current cached result.</summary>
    [HttpPost("awards/sam/{id:guid}/request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RequestAnalysis(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty || !await service.RequestAsync(id, ct)) return NotFound();
        return AcceptedAtAction(nameof(Get), new { id }, null);
    }
}
