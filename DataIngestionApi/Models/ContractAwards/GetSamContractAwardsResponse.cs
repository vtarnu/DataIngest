using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class GetSamContractAwardsResponse
{
    [JsonPropertyName("totalRecords")]
    public string? TotalRecords { get; init; }

    [JsonPropertyName("limit")]
    public string? Limit { get; init; }

    [JsonPropertyName("offset")]
    public string? Offset { get; init; }

    [JsonPropertyName("piidAggregation")]
    public SamContractAwardsPiidAggregation? PiidAggregation { get; init; }

    [JsonPropertyName("awardSummary")]
    public IReadOnlyList<SamContractAwardSummary> AwardSummary { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }

}
