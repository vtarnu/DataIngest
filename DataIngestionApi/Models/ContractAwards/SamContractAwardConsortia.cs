using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardConsortia
{
    [JsonPropertyName("memberFlag")]
    public string? MemberFlag { get; init; }

    [JsonPropertyName("uei")]
    public string? Uei { get; init; }

    [JsonPropertyName("legalBusinessName")]
    public string? LegalBusinessName { get; init; }

    [JsonPropertyName("cageCode")]
    public string? CageCode { get; init; }

    [JsonPropertyName("streetAddress")]
    public string? StreetAddress { get; init; }

    [JsonPropertyName("streetAddress2")]
    public string? StreetAddress2 { get; init; }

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
