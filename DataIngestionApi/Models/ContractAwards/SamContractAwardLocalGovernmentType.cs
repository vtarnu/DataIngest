using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardLocalGovernmentType
{
    [JsonPropertyName("usLocalGovernment")]
    public string? UsLocalGovernment { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("county")]
    public string? County { get; init; }

    [JsonPropertyName("intermunicipal")]
    public string? Intermunicipal { get; init; }

    [JsonPropertyName("localGovernmentOwned")]
    public string? LocalGovernmentOwned { get; init; }

    [JsonPropertyName("municipality")]
    public string? Municipality { get; init; }

    [JsonPropertyName("schooldistrict")]
    public string? SchoolDistrict { get; init; }

    [JsonPropertyName("township")]
    public string? Township { get; init; }

}
