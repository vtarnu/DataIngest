namespace GovernmentDataAssistant.Api.Models.Users;

/// <summary>Current analysis request for a company profile.</summary>
public sealed record CompanyAnalysisResponse(
    string Status,
    long? RequestVersion,
    DateTimeOffset? RequestedUtc,
    DateTimeOffset? CompletedUtc);
