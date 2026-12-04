using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamOpportunityAwardee
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("ueiSAM")]
    public string? UeiSam { get; init; }

    [JsonPropertyName("location")]
    public SamOpportunityAddress? Location { get; init; }
}
