using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDetailedLegislativeMandates
{
    [JsonPropertyName("clingerCohenAct")]
    public SamContractAwardsCodeName? ClingerCohenAct { get; init; }

    [JsonPropertyName("materialsSuppliesArticlesEquipment")]
    public SamContractAwardsCodeName? MaterialsSuppliesArticlesEquipment { get; init; }

    [JsonPropertyName("laborStandards")]
    public SamContractAwardsCodeName? LaborStandards { get; init; }

    [JsonPropertyName("constructionWageRateRequirements")]
    public SamContractAwardsCodeName? ConstructionWageRateRequirements { get; init; }

    [JsonPropertyName("interagencyContractingAuthority")]
    public SamContractAwardsCodeName? InteragencyContractingAuthority { get; init; }

    [JsonPropertyName("otherStatutoryAuthority")]
    public string? OtherStatutoryAuthority { get; init; }

    [JsonPropertyName("additionalReporting")]
    public SamContractAwardsCodeName? AdditionalReporting { get; init; }

}
