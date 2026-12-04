using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeLocation
{
    [JsonPropertyName("streetAddress1")]
    public string? StreetAddress1 { get; init; }

    [JsonPropertyName("streetAddress2")]
    public string? StreetAddress2 { get; init; }

    [JsonPropertyName("streetAddress3")]
    public string? StreetAddress3 { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("state")]
    public SamContractAwardsCodeName? State { get; init; }

    [JsonPropertyName("province")]
    public string? Province { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }

    [JsonPropertyName("country")]
    public SamContractAwardsCodeName? Country { get; init; }

    [JsonPropertyName("congressionalDistrict")]
    public string? CongressionalDistrict { get; init; }

    [JsonPropertyName("phoneNumber")]
    public string? PhoneNumber { get; init; }

    [JsonPropertyName("faxNumber")]
    public string? FaxNumber { get; init; }

    [JsonPropertyName("awardeeLocationDisabledFlag")]
    public string? AwardeeLocationDisabledFlag { get; init; }

    [JsonPropertyName("awardeeDataSource")]
    public string? AwardeeDataSource { get; init; }

}
