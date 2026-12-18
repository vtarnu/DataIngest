namespace GovernmentDataAssistant.Api.Models;

/// <summary>Source facts and optional company-specific AI score for an open opportunity.</summary>
public sealed record OpportunitySearchResponse(
    Guid OpportunityId,
    string? NoticeId,
    string? OpportunityKind,
    string? Title,
    string? Agency,
    string? NaicsCode,
    string? UiLink,
    string? DescriptionExcerpt,
    decimal? FitScore,
    string? Recommendation,
    string ScoreStatus);
