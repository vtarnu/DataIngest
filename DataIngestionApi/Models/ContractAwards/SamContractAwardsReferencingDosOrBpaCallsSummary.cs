using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardsReferencingDosOrBpaCallsSummary
{
    [JsonPropertyName("baseCount")]
    public string? BaseCount { get; init; }

    [JsonPropertyName("totalCount")]
    public string? TotalCount { get; init; }

    [JsonPropertyName("totalDollars")]
    public string? TotalDollars { get; init; }

}
