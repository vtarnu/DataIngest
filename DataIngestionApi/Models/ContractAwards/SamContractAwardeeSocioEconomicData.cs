using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeSocioEconomicData
{
    [JsonPropertyName("alaskanNativeCorporationOwnedFirm")]
    public string? AlaskanNativeCorporationOwnedFirm { get; init; }

    [JsonPropertyName("americanIndianOwned")]
    public string? AmericanIndianOwned { get; init; }

    [JsonPropertyName("indianTribeFederallyRecognized")]
    public string? IndianTribeFederallyRecognized { get; init; }

    [JsonPropertyName("nativeHawaiianOrganizationOwnedFirm")]
    public string? NativeHawaiianOrganizationOwnedFirm { get; init; }

    [JsonPropertyName("triballyOwnedFirm")]
    public string? TriballyOwnedFirm { get; init; }

    [JsonPropertyName("veteranOwnedBusiness")]
    public string? VeteranOwnedBusiness { get; init; }

    [JsonPropertyName("serviceDisabledVeteranOwnedBusiness")]
    public string? ServiceDisabledVeteranOwnedBusiness { get; init; }

    [JsonPropertyName("serviceDisabledVeteranOwnedBusinessJointVenture")]
    public string? ServiceDisabledVeteranOwnedBusinessJointVenture { get; init; }

    [JsonPropertyName("VerySmallBusiness")]
    public string? VerySmallBusiness { get; init; }

    [JsonPropertyName("isMinorityOwnedBusiness")]
    public SamContractAwardMinorityOwnedBusiness? IsMinorityOwnedBusiness { get; init; }

    [JsonPropertyName("womenOwnedBusiness")]
    public string? WomenOwnedBusiness { get; init; }

    [JsonPropertyName("womenOwnedSmallBusiness")]
    public string? WomenOwnedSmallBusiness { get; init; }

    [JsonPropertyName("economicallyDisadvantagedWomenOwnedSmallBusiness")]
    public string? EconomicallyDisadvantagedWomenOwnedSmallBusiness { get; init; }

    [JsonPropertyName("womenOwnedSmallBusinessJointVenture")]
    public string? WomenOwnedSmallBusinessJointVenture { get; init; }

    [JsonPropertyName("economicallyDisadvantagedWomenOwnedSmallBusinessJointVenture")]
    public string? EconomicallyDisadvantagedWomenOwnedSmallBusinessJointVenture { get; init; }

    [JsonPropertyName("emergingSmallBusiness")]
    public string? EmergingSmallBusiness { get; init; }

    [JsonPropertyName("smallBusinessJointVenture")]
    public string? SmallBusinessJointVenture { get; init; }

}
