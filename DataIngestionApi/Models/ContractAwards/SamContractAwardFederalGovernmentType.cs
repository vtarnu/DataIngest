using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardFederalGovernmentType
{
    [JsonPropertyName("usFederalGovernment")]
    public string? UsFederalGovernment { get; init; }

    [JsonPropertyName("federalAgency")]
    public string? FederalAgency { get; init; }

    [JsonPropertyName("federallyFundedResearchAndDevelopmentCorp")]
    public string? FederallyFundedResearchAndDevelopmentCorp { get; init; }

}
