using DataIngestionApi.Models;
using DataIngestionApi.Security;
using DataIngestionApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionApi.Controllers;

[ApiController]
[Route("api/ingestion/schedule")]
public sealed class ScheduleController(
    GovernmentDataSyncControl control,
    IConfiguration configuration,
    IGrantsGovOpportunityIngestionService grantsGovIngestionService,
    ILogger<ScheduleController> logger) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public IActionResult SetScheduleState(
        [FromBody] SetScheduleStateRequest request,
        [FromHeader(Name = "X-Schedule-Control-Key")] string? suppliedKey)
    {
        var configuredKey = configuration["ScheduleControl:ApiKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            logger.LogError("Schedule control was requested, but its API key is not configured.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Schedule control is not configured",
                Detail = "Configure ScheduleControl:ApiKey through a secure configuration provider."
            });
        }

        if (!ScheduleControlKeyValidator.KeysMatch(configuredKey, suppliedKey))
        {
            return Unauthorized();
        }

        control.SetEnabled(request.Enabled);
        return Ok(new { enabled = control.IsEnabled });
    }

    [HttpPost("grants")]
    [EndpointSummary("Run Grants.gov opportunity ingestion")]
    [EndpointDescription("Searches all posted Grants.gov opportunities and persists the results. Returns each search response and detail response fetched for up to 100 records per run. Requires the schedule control key.")]
    [ProducesResponseType(typeof(GrantsGovIngestionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<GrantsGovIngestionResult>> IngestGrants(
        [FromHeader(Name = "X-Schedule-Control-Key")] string? suppliedKey,
        CancellationToken cancellationToken)
    {
        var configuredKey = configuration["ScheduleControl:ApiKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Schedule control is not configured",
                Detail = "Configure ScheduleControl:ApiKey through a secure configuration provider."
            });
        }

        if (!ScheduleControlKeyValidator.KeysMatch(configuredKey, suppliedKey))
        {
            logger.LogWarning("Rejected manual Grants.gov ingestion request with an invalid schedule control key.");
            return Unauthorized();
        }

        logger.LogInformation("Accepted manual Grants.gov ingestion request.");
        try
        {
            return Ok(await grantsGovIngestionService.IngestAsync(includeResponsePayloads: true, cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "Manual Grants.gov ingestion failed while calling the external service.");
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Title = "Grants.gov opportunity service is unavailable.",
                Detail = exception.StatusCode is null
                    ? "The request to Grants.gov failed. Try again later."
                    : $"Grants.gov returned HTTP {(int)exception.StatusCode.Value}."
            });
        }
    }

}
