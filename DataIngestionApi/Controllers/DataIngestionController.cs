using DataIngestionApi.Models;
using DataIngestionApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionApi.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class DataIngestionController(
    SamContractOpportunitiesClient opportunitiesClient,
    UsaSpendingAwardsClient awardsClient,
    SamContractAwardsClient contractAwardsClient) : ControllerBase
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
            var opportunities = await opportunitiesClient.GetContractOpportunitiesAsync(input, cancellationToken);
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
    [ProducesResponseType(typeof(GetSamContractAwardsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<GetSamContractAwardsResponse>> GetSamContractAwards(
        [FromQuery] GetSamContractAwardsInput input,
        CancellationToken cancellationToken)
    {
        try
        {
            var awards = await contractAwardsClient.GetSamContractAwardsAsync(input, cancellationToken);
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
