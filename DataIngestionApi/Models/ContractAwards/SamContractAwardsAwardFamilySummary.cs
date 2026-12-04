using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardsAwardFamilySummary
{
    [JsonPropertyName("count")]
    public string? Count { get; init; }

    [JsonPropertyName("totalDollars")]
    public string? TotalDollars { get; init; }

}
