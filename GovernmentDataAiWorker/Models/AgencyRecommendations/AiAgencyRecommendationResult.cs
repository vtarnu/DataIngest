using System.Text.Json.Serialization;

namespace GovernmentDataAiWorker.Models.AgencyRecommendations;

public sealed class AiAgencyRecommendationResult
{
    [JsonPropertyName("recommendationScore")]
    public int RecommendationScore { get; init; }

    [JsonPropertyName("rationale")]
    public string Rationale { get; init; } = string.Empty;

    [JsonPropertyName("supportingEvidence")]
    public List<string> SupportingEvidence { get; init; } = [];

    [JsonPropertyName("uncertainties")]
    public List<string> Uncertainties { get; init; } = [];
}
