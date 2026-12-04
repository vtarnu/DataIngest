using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeOrganizationFactors
{
    [JsonPropertyName("subchapterSCorporation")]
    public string? SubchapterSCorporation { get; init; }

    [JsonPropertyName("limitedLiabilityCorporation")]
    public string? LimitedLiabilityCorporation { get; init; }

    [JsonPropertyName("foreignOwned")]
    public string? ForeignOwned { get; init; }

    [JsonPropertyName("theAbilityOneProgram")]
    public string? TheAbilityOneProgram { get; init; }

    [JsonPropertyName("profitStructure")]
    public SamContractAwardProfitStructure? ProfitStructure { get; init; }

    [JsonPropertyName("organizationType")]
    public string? OrganizationType { get; init; }

    [JsonPropertyName("stateOfIncorporation")]
    public SamContractAwardsCodeName? StateOfIncorporation { get; init; }

    [JsonPropertyName("countryOfIncorporation")]
    public SamContractAwardsCodeName? CountryOfIncorporation { get; init; }

}
