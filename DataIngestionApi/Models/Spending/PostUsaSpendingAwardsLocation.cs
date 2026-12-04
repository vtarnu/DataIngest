using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsLocation
{
    [Required]
    [JsonPropertyName("country")]
    public required string Country { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("county")]
    public string? County { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("district_original")]
    public string? DistrictOriginal { get; init; }

    [JsonPropertyName("district_current")]
    public string? DistrictCurrent { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }
}
