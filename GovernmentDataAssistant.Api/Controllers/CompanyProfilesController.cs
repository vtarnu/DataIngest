using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Identity;
using GovernmentDataAssistant.Api.Models.Users;
using GovernmentDataAssistant.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GovernmentDataAssistant.Api.Controllers;

[ApiController]
[Route("api/company-profiles")]
[Authorize(Policy = "AssistantAccess")]
public sealed class CompanyProfilesController(
    AuthenticatedUserService authenticatedUserService,
    UserCompanyRepository repository,
    ICompanyAnalysisService analysisService,
    SamEntityVerificationService samEntityVerificationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CompanyProfileResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CompanyProfileResponse>>> List(CancellationToken cancellationToken)
    {
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
        {
            return Forbid();
        }

        return Ok(await repository.GetCompanyProfilesAsync(userId.Value, cancellationToken));
    }

    [HttpGet("{companyProfileId:guid}")]
    [ProducesResponseType<CompanyProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompanyProfileResponse>> Get(
        Guid companyProfileId,
        CancellationToken cancellationToken)
    {
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
        {
            return Forbid();
        }

        var profile = await repository.GetCompanyProfileAsync(userId.Value, companyProfileId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet("{companyProfileId:guid}/analysis")]
    [ProducesResponseType<CompanyAnalysisResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompanyAnalysisResponse>> GetAnalysis(
        Guid companyProfileId, CancellationToken cancellationToken)
    {
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
            return Forbid();

        var analysis = await analysisService.GetAsync(userId.Value, companyProfileId, cancellationToken);
        return analysis is null ? NotFound() : Ok(analysis);
    }

    /// <summary>Requests or retries company analysis without duplicating an active request.</summary>
    [HttpPost("{companyProfileId:guid}/analysis")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestAnalysis(Guid companyProfileId, CancellationToken cancellationToken)
    {
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
            return Forbid();

        var result = await analysisService.RequestAsync(userId.Value, companyProfileId, cancellationToken);
        return result switch
        {
            CompanyAnalysisRequestResult.Accepted => AcceptedAtAction(nameof(GetAnalysis), new { companyProfileId }, null),
            CompanyAnalysisRequestResult.NotFound => NotFound(),
            CompanyAnalysisRequestResult.InvalidProfile => Conflict(new ProblemDetails
            {
                Title = "Company profile needs verification",
                Detail = "Ask the profile owner to verify an active SAM registration and provide a NAICS code or capabilities."
            }),
            _ => throw new InvalidOperationException("Unexpected company analysis request result.")
        };
    }

    [HttpPost]
    [ProducesResponseType<CompanyProfileResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CompanyProfileResponse>> Create(
        [FromBody] CreateCompanyProfileRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateProfile(request.CompanyName, request.Website, request.Description,
            request.Capabilities, request.PrimaryNAICS, request.SamUei);
        if (validationError is not null)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid company profile", Detail = validationError });
        }

        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
        {
            return Forbid();
        }

        var verifiedEntity = await ResolveSamEntityAsync(request.SamUei, cancellationToken);
        if (verifiedEntity.Error is not null)
        {
            return UnprocessableEntity(new ProblemDetails { Title = "SAM registration could not be verified", Detail = verifiedEntity.Error });
        }

        var companyProfileId = await repository.CreateCompanyProfileAsync(
            userId.Value, request, verifiedEntity.Entity?.SamEntityId, verifiedEntity.Entity?.Uei, cancellationToken);
        var created = await repository.GetCompanyProfileAsync(userId.Value, companyProfileId, cancellationToken)
            ?? throw new InvalidOperationException("The newly created company profile could not be read back.");
        return CreatedAtAction(nameof(Get), new { companyProfileId }, created);
    }

    [HttpPut("{companyProfileId:guid}")]
    [ProducesResponseType<CompanyProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CompanyProfileResponse>> Update(
        Guid companyProfileId,
        [FromBody] UpdateCompanyProfileRequest request,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateProfile(request.CompanyName, request.Website, request.Description,
            request.Capabilities, request.PrimaryNAICS, request.SamUei);
        if (validationError is not null)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid company profile", Detail = validationError });
        }

        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
        {
            return Forbid();
        }

        var verifiedEntity = await ResolveSamEntityAsync(request.SamUei, cancellationToken);
        if (verifiedEntity.Error is not null)
        {
            return UnprocessableEntity(new ProblemDetails { Title = "SAM registration could not be verified", Detail = verifiedEntity.Error });
        }

        var updated = await repository.UpdateCompanyProfileAsync(
            userId.Value,
            companyProfileId,
            request,
            verifiedEntity.Entity?.SamEntityId,
            verifiedEntity.Entity?.Uei,
            cancellationToken);
        if (!updated)
        {
            return NotFound();
        }

        var profile = await repository.GetCompanyProfileAsync(userId.Value, companyProfileId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPost("verify-sam")]
    [ProducesResponseType<SamEntityVerificationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SamEntityVerificationResponse>> VerifySamEntity(
        [FromBody] VerifySamEntityRequest request,
        CancellationToken cancellationToken)
    {
        var userId = await authenticatedUserService.EnsureUserAsync(User, cancellationToken);
        if (userId is null)
        {
            return Forbid();
        }

        try
        {
            return Ok(await samEntityVerificationService.VerifyAsync(request.Uei, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid UEI", Detail = exception.Message });
        }
    }

    private async Task<(SamEntityVerificationResponse? Entity, string? Error)> ResolveSamEntityAsync(
        string? uei,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(uei))
        {
            return (null, null);
        }

        SamEntityVerificationResponse entity;
        try
        {
            entity = await samEntityVerificationService.VerifyAsync(uei, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            return (null, exception.Message);
        }

        if (!entity.Found)
        {
            return (null, "SAM.gov did not return an entity for the supplied UEI.");
        }

        if (!entity.IsSAMRegistered)
        {
            return (null, "The entity exists but SAM.gov does not report an active registration.");
        }

        return (entity, null);
    }

    private static string? ValidateProfile(
        string companyName,
        string? website,
        string? description,
        string? capabilities,
        string? primaryNaics,
        string? samUei)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            return "CompanyName is required.";
        }

        if (string.IsNullOrWhiteSpace(samUei))
        {
            return "A verified SAM.gov UEI is required.";
        }

        if (string.IsNullOrWhiteSpace(primaryNaics) && string.IsNullOrWhiteSpace(capabilities))
        {
            return "Provide a primary NAICS code or describe your capabilities.";
        }

        if (description?.Length > 20000 || capabilities?.Length > 12000)
        {
            return "Description and Capabilities exceed the supported size limits.";
        }

        if (!string.IsNullOrWhiteSpace(website)
            && (!Uri.TryCreate(website, UriKind.Absolute, out var websiteUri)
                || (websiteUri.Scheme != Uri.UriSchemeHttp && websiteUri.Scheme != Uri.UriSchemeHttps)))
        {
            return "Website must be an absolute HTTP or HTTPS URL.";
        }

        if (!string.IsNullOrWhiteSpace(primaryNaics)
            && (primaryNaics.Length is < 2 or > 6 || primaryNaics.Any(character => !char.IsAsciiDigit(character))))
        {
            return "PrimaryNAICS must contain 2-6 digits.";
        }

        return null;
    }
}
