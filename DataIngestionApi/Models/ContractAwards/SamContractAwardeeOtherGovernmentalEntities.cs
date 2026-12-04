using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeOtherGovernmentalEntities
{
    [JsonPropertyName("airportAuthority")]
    public string? AirportAuthority { get; init; }

    [JsonPropertyName("councilOfGovernments")]
    public string? CouncilOfGovernments { get; init; }

    [JsonPropertyName("housingAuthoritiesPublicTribal")]
    public string? HousingAuthoritiesPublicTribal { get; init; }

    [JsonPropertyName("interstateEntity")]
    public string? InterstateEntity { get; init; }

    [JsonPropertyName("planningCommission")]
    public string? PlanningCommission { get; init; }

    [JsonPropertyName("portAuthority")]
    public string? PortAuthority { get; init; }

    [JsonPropertyName("transitAuthority")]
    public string? TransitAuthority { get; init; }

}
