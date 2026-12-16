using System.Security.Cryptography;
using System.Text;
using DataIngestionApi.Models;
using DataIngestionApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionApi.Controllers;

[ApiController]
[Route("api/ingestion/schedule")]
public sealed class ScheduleController(
    GovernmentDataSyncControl control,
    IConfiguration configuration,
    IGrantsGovOpportunityIngestionService grantsGovIngestionService) : ControllerBase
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
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Schedule control is not configured",
                Detail = "Configure ScheduleControl:ApiKey through a secure configuration provider."
            });
        }

        if (!KeysMatch(configuredKey, suppliedKey))
        {
            return Unauthorized();
        }

        control.SetEnabled(request.Enabled);
        return Ok(new { enabled = control.IsEnabled });
    }

    [HttpPost("grants")]
    [EndpointSummary("Run Grants.gov opportunity ingestion")]
    [EndpointDescription("Searches all posted Grants.gov opportunities and persists the results. Full opportunity details are fetched for up to 100 records per run. Requires the schedule control key.")]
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

        if (!KeysMatch(configuredKey, suppliedKey))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await grantsGovIngestionService.IngestAsync(cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Title = "Grants.gov opportunity service is unavailable.",
                Detail = exception.StatusCode is null
                    ? "The request to Grants.gov failed. Try again later."
                    : $"Grants.gov returned HTTP {(int)exception.StatusCode.Value}."
            });
        }
    }

    private static bool KeysMatch(string configuredKey, string? suppliedKey)
    {
        if (string.IsNullOrEmpty(suppliedKey))
        {
            return false;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(configuredKey);
        var suppliedBytes = Encoding.UTF8.GetBytes(suppliedKey);
        return expectedBytes.Length == suppliedBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}
