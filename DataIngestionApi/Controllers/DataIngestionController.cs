using DataIngestionApi.Models;
using DataIngestionApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionApi.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class DataIngestionController(
    SamContractOpportunitiesClient opportunitiesClient,
    UsaSpendingAwardsClient awardsClient,
    SamContractAwardsClient contractAwardsClient,
    GovernmentDataRepository dataRepository,
    ILogger<DataIngestionController> logger) : ControllerBase
{
    [HttpGet("contract-opportunities", Name = "GetContractOpportunities")]
    [ProducesResponseType(typeof(GetSamContractOpportunitiesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<GetSamContractOpportunitiesResponse>> GetContractOpportunities(
        [FromQuery] GetSamContractOpportunitiesInput input,
        CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation(
                "Received opportunities ingestion request for posted dates {PostedFrom}-{PostedTo}, offset {Offset}, limit {Limit}",
                input.PostedFrom, input.PostedTo, input.Offset, input.Limit);
            var opportunities = await opportunitiesClient.GetContractOpportunitiesAsync(input, cancellationToken);
            logger.LogInformation(
                "Persisting SAM.gov opportunities page at offset {Offset}: {RecordCount} records of {TotalRecords}; notice IDs {FirstNoticeId} through {LastNoticeId}",
                opportunities.Offset,
                opportunities.OpportunitiesData.Count,
                opportunities.TotalRecords,
                opportunities.OpportunitiesData.FirstOrDefault()?.NoticeId,
                opportunities.OpportunitiesData.LastOrDefault()?.NoticeId);
            await dataRepository.SaveOpportunitiesAsync(opportunities, cancellationToken);
            logger.LogInformation(
                "Completed opportunities ingestion for offset {Offset}: {RecordCount} records persisted",
                opportunities.Offset, opportunities.OpportunitiesData.Count);
            return Ok(opportunities);
        }
        catch (HttpRequestException exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Title = "SAM.gov opportunities service is unavailable.",
                Detail = exception.StatusCode is null
                    ? "The request to SAM.gov failed. Try again later."
                    : $"SAM.gov returned HTTP {(int)exception.StatusCode.Value}."
            });
        }
    }

    [HttpPost("usaspending-awards", Name = "SearchUsaSpendingAwards")]
    [ProducesResponseType(typeof(PostUsaSpendingAwardsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<PostUsaSpendingAwardsResponse>> SearchUsaSpendingAwards(
        [FromBody] PostUsaSpendingAwardsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var awards = await awardsClient.SearchAsync(request, cancellationToken);
            await dataRepository.SaveSpendingAwardsAsync(awards, cancellationToken);
            return Ok(awards);
        }
        catch (HttpRequestException exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Title = "USAspending.gov awards service is unavailable.",
                Detail = exception.StatusCode is null
                    ? "The request to USAspending.gov failed. Try again later."
                    : $"USAspending.gov returned HTTP {(int)exception.StatusCode.Value}."
            });
        }
    }

    [HttpGet("contract-awards", Name = "GetSamContractAwards")]
    [Produces("application/json", "text/csv")]
    [ProducesResponseType(typeof(GetSamContractAwardsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetSamContractAwards(
        [FromQuery] GetSamContractAwardsInput input,
        CancellationToken cancellationToken,
        [FromHeader(Name = "x-Api-Roles")] string? apiRoles)
    {
        try
        {
            if (string.Equals(input.Format, "csv", StringComparison.OrdinalIgnoreCase))
            {
                var csv = await contractAwardsClient.GetSamContractAwardsCsvAsync(input, cancellationToken, apiRoles);
                return Content(csv, "text/csv; charset=utf-8");
            }

            var awards = await contractAwardsClient.GetSamContractAwardsAsync(input, cancellationToken, apiRoles);
            await dataRepository.SaveContractAwardsAsync(awards, cancellationToken);
            return Ok(awards);
        }
        catch (HttpRequestException exception)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails
            {
                Title = "SAM.gov contract-awards service is unavailable.",
                Detail = exception.StatusCode is null
                    ? "The request to SAM.gov failed. Try again later."
                    : $"SAM.gov returned HTTP {(int)exception.StatusCode.Value}."
            });
        }
    }
}
