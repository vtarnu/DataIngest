using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardContractData
{
    [JsonPropertyName("part8OrPart13")]
    public string? Part8OrPart13 { get; init; }

    [JsonPropertyName("costOrPricingData")]
    public SamContractAwardsCodeName? CostOrPricingData { get; init; }

    [JsonPropertyName("purchaseCardAsPaymentMethod")]
    public SamContractAwardsCodeName? PurchaseCardAsPaymentMethod { get; init; }

    [JsonPropertyName("undefinitizedAction")]
    public SamContractAwardsCodeName? UndefinitizedAction { get; init; }

    [JsonPropertyName("costAccountingStandardsClause")]
    public SamContractAwardsCodeName? CostAccountingStandardsClause { get; init; }

    [JsonPropertyName("natureOfServices")]
    public SamContractAwardsCodeName? NatureOfServices { get; init; }

    [JsonPropertyName("emergencyAcquisition")]
    public SamContractAwardsCodeName? EmergencyAcquisition { get; init; }

    [JsonPropertyName("numberOfActions")]
    public string? NumberOfActions { get; init; }

    [JsonPropertyName("referencedIDVPart8OrPart13")]
    public string? ReferencedIdvPart8OrPart13 { get; init; }

    [JsonPropertyName("referencedIDVType")]
    public SamContractAwardsCodeName? ReferencedIdvType { get; init; }

    [JsonPropertyName("referencedIDVMultipleOrSingle")]
    public SamContractAwardsCodeName? ReferencedIdvMultipleOrSingle { get; init; }

}
