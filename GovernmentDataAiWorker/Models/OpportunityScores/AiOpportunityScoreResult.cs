using System.Text.Json.Serialization;

namespace GovernmentDataAiWorker.Models.OpportunityScores;

public sealed class AiOpportunityScoreResult
{
    [JsonPropertyName("score")]
    public decimal Score { get; init; }

    [JsonPropertyName("recommendation")]
    public string Recommendation { get; init; } = string.Empty;

    [JsonPropertyName("rationale")]
    public string Rationale { get; init; } = string.Empty;

    [JsonPropertyName("matchingCapabilities")]
    public List<string> MatchingCapabilities { get; init; } = [];

    [JsonPropertyName("supportingEvidence")]
    public List<string> SupportingEvidence { get; init; } = [];

    [JsonPropertyName("risks")]
    public List<string> Risks { get; init; } = [];
}
