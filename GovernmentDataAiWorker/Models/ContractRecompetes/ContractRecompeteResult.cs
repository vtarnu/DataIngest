using System.Text.Json.Serialization;

namespace GovernmentDataAiWorker.Models.ContractRecompetes;

public sealed class ContractRecompeteResult
{
    [JsonPropertyName("estimatedRecompeteDate")]
    public string? EstimatedRecompeteDate { get; init; }

    [JsonPropertyName("confidenceScore")]
    public decimal ConfidenceScore { get; init; }

    [JsonPropertyName("recommendedPreparationDate")]
    public string? RecommendedPreparationDate { get; init; }
}
