using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public class SamOpportunityAddress
{
    [JsonPropertyName("streetAddress")]
    public string? StreetAddress { get; init; }

    [JsonPropertyName("streetAddress2")]
    public string? StreetAddress2 { get; init; }

    [JsonPropertyName("city")]
    public SamOpportunityCodeName? City { get; init; }

    [JsonPropertyName("state")]
    public SamOpportunityCodeName? State { get; init; }

    [JsonPropertyName("country")]
    public SamOpportunityCodeName? Country { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }
}
