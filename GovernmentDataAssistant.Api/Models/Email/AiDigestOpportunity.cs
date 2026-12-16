namespace GovernmentDataAssistant.Api.Models.Email;

public sealed record AiDigestOpportunity(
    string? Title,
    string? Agency,
    string? NaicsCode,
    DateTime? ResponseDeadline,
    string? UiLink,
    decimal? FitScore,
    string? Recommendation,
    string? OpportunityKind);
