using ContractSummaries;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/contract-summaries")]
[Authorize(Policy = "AssistantAccess")]
[EnableRateLimiting("assistant")]
public sealed class ContractSummariesController(IContractSummaryService service) : ControllerBase
{
    /// <summary>Search award identifiers by prefix. USAspending results are unverified until requested.</summary>
    [HttpGet("awards")]
    [ProducesResponseType<IReadOnlyList<AwardSearchResult>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AwardSearchResult>>> Search(
        [FromQuery] string source, [FromQuery] string prefix, CancellationToken ct)
    {
        if (!ValidSource(source) || string.IsNullOrWhiteSpace(prefix) || prefix.Trim().Length is < 3 or > 300)
            return BadRequest(new ProblemDetails { Title = "Provide a valid source and an award number prefix of 3 to 300 characters." });
        return Ok(await service.SearchAsync(source, prefix.Trim(), ct));
    }

    /// <summary>Get award facts and cached summary status without requesting generation.</summary>
    [HttpGet("awards/{source}/{id:guid}")]
    [ProducesResponseType<ContractAwardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractAwardResponse>> Get(string source, Guid id, CancellationToken ct)
    {
        if (!ValidSource(source) || id == Guid.Empty) return NotFound();
        var award = await service.GetAsync(source, id, ct);
        return award is null ? NotFound() : Ok(award);
    }

    /// <summary>Explicitly request an award summary, or reuse a current cached summary.</summary>
    [HttpPost("awards/{source}/{id:guid}/request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> RequestSummary(string source, Guid id, CancellationToken ct)
    {
        if (!ValidSource(source) || id == Guid.Empty) return NotFound();
        var result = await service.RequestAsync(source, id, ct);
        return result switch
        {
            ContractSummaryRequestResult.Accepted => AcceptedAtAction(nameof(Get), new { source, id }, null),
            ContractSummaryRequestResult.NotFound => NotFound(),
            ContractSummaryRequestResult.Unverified => UnprocessableEntity(new ProblemDetails
            {
                Title = "The USAspending award could not be verified as a contract.",
                Detail = "Grants and records without a verifiable USAspending award identifier cannot be summarized."
            }),
            ContractSummaryRequestResult.VerificationUnavailable => StatusCode(StatusCodes.Status502BadGateway,
                new ProblemDetails { Title = "USAspending verification is unavailable. Try again later." }),
            _ => Conflict(new ProblemDetails { Title = "The award changed during verification. Try again." })
        };
    }

    private static bool ValidSource(string? source) => source is "sam" or "usaspending";
}
