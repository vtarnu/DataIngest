using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeRegistrationDetails
{
    [JsonPropertyName("registrationDate")]
    public string? RegistrationDate { get; init; }

    [JsonPropertyName("renewalDate")]
    public string? RenewalDate { get; init; }

    [JsonPropertyName("divisionName")]
    public string? DivisionName { get; init; }

    [JsonPropertyName("divisionNumberOrOfficeCode")]
    public string? DivisionNumberOrOfficeCode { get; init; }

}
