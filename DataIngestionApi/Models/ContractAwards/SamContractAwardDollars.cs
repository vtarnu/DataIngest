using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDollars
{
    [JsonPropertyName("actionObligation")]
    public string? ActionObligation { get; init; }

    [JsonPropertyName("baseDollarsObligated")]
    public string? BaseDollarsObligated { get; init; }

    [JsonPropertyName("baseAndExercisedOptionsValue")]
    public string? BaseAndExercisedOptionsValue { get; init; }

    [JsonPropertyName("baseAndAllOptionsValue")]
    public string? BaseAndAllOptionsValue { get; init; }

    [JsonPropertyName("feePaidForUseOfService")]
    public string? FeePaidForUseOfService { get; init; }

    [JsonPropertyName("totalEstimatedOrderValue")]
    public string? TotalEstimatedOrderValue { get; init; }

    [JsonPropertyName("nonGovernmentDollars")]
    public string? NonGovernmentDollars { get; init; }

}
