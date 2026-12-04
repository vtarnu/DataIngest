using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardBusinessOrOrganization
{
    [JsonPropertyName("corporateEntityNotTaxExempt")]
    public string? CorporateEntityNotTaxExempt { get; init; }

    [JsonPropertyName("corporateEntityTaxExempt")]
    public string? CorporateEntityTaxExempt { get; init; }

    [JsonPropertyName("partnershipOrLimitedLiabilityPartnership")]
    public string? PartnershipOrLimitedLiabilityPartnership { get; init; }

    [JsonPropertyName("soleProprietorship")]
    public string? SoleProprietorship { get; init; }

    [JsonPropertyName("smallAgriculturalCooperative")]
    public string? SmallAgriculturalCooperative { get; init; }

    [JsonPropertyName("internationalOrganization")]
    public string? InternationalOrganization { get; init; }

}
