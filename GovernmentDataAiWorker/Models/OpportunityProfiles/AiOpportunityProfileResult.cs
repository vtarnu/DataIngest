using System.Text.Json.Serialization;

namespace GovernmentDataAiWorker.Models.OpportunityProfiles;

public sealed class AiOpportunityProfileResult
{
    [JsonPropertyName("summary")]
    public string Summary { get; init; } = string.Empty;

    [JsonPropertyName("keywords")]
    public List<string> Keywords { get; init; } = [];

    [JsonPropertyName("requiredCapabilities")]
    public List<string> RequiredCapabilities { get; init; } = [];

    [JsonPropertyName("recommendedBusinessTypes")]
    public List<string> RecommendedBusinessTypes { get; init; } = [];

    [JsonPropertyName("complexityScore")]
    public int ComplexityScore { get; init; }

    [JsonPropertyName("estimatedContractSizeCategory")]
    public string EstimatedContractSizeCategory { get; init; } = string.Empty;
}
