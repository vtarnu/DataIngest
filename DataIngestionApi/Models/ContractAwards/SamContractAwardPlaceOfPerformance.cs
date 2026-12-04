using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardPlaceOfPerformance
{
    [JsonPropertyName("city")]
    public SamContractAwardsCodeName? City { get; init; }

    [JsonPropertyName("county")]
    public SamContractAwardsCodeName? County { get; init; }

    [JsonPropertyName("state")]
    public SamContractAwardsCodeName? State { get; init; }

    [JsonPropertyName("zipCode")]
    public string? ZipCode { get; init; }

    [JsonPropertyName("congressionalDistrict")]
    public string? CongressionalDistrict { get; init; }

    [JsonPropertyName("country")]
    public SamContractAwardsCodeName? Country { get; init; }

}
