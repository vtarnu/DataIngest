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
    IConfiguration configuration) : ControllerBase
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
