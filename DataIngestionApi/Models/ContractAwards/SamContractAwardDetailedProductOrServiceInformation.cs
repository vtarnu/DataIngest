using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDetailedProductOrServiceInformation
{
    [JsonPropertyName("recoveredMaterialClauses")]
    public SamContractAwardsCodeName? RecoveredMaterialClauses { get; init; }

    [JsonPropertyName("productOrService")]
    public SamContractAwardProductOrService? ProductOrService { get; init; }

    [JsonPropertyName("principalNaics")]
    public IReadOnlyList<SamContractAwardsCodeName>? PrincipalNaics { get; init; }

    [JsonPropertyName("contractBundling")]
    public SamContractAwardsCodeName? ContractBundling { get; init; }

    [JsonPropertyName("dodAcquisitionProgram")]
    public SamContractAwardsCodeName? DodAcquisitionProgram { get; init; }

    [JsonPropertyName("dodClaimantProgram")]
    public SamContractAwardsCodeName? DodClaimantProgram { get; init; }

    [JsonPropertyName("gfeGfp")]
    public SamContractAwardsCodeName? GfeGfp { get; init; }

    [JsonPropertyName("informationTechnologyCommercialItemCategory")]
    public SamContractAwardsCodeName? InformationTechnologyCommercialItemCategory { get; init; }

    [JsonPropertyName("countryOfOrigin")]
    public SamContractAwardsCodeName? CountryOfOrigin { get; init; }

    [JsonPropertyName("naicsSource")]
    public SamContractAwardsCodeName? NaicsSource { get; init; }

    [JsonPropertyName("idvNAICS")]
    public SamContractAwardsCodeName? IdvNaics { get; init; }

    [JsonPropertyName("descriptionOfContractRequirement")]
    public string? DescriptionOfContractRequirement { get; init; }

    [JsonPropertyName("useOfEpaDesignatedProducts")]
    public SamContractAwardsCodeName? UseOfEpaDesignatedProducts { get; init; }

    [JsonPropertyName("placeOfManufacture")]
    public SamContractAwardsCodeName? PlaceOfManufacture { get; init; }

    [JsonPropertyName("domesticOrForeignEntity")]
    public SamContractAwardsCodeName? DomesticOrForeignEntity { get; init; }

    [JsonPropertyName("seaTransportation")]
    public SamContractAwardSeaTransportation? SeaTransportation { get; init; }

}
