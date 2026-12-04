using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeCertifications
{
    [JsonPropertyName("sbaCertified8aProgramParticipant")]
    public string? SbaCertified8aProgramParticipant { get; init; }

    [JsonPropertyName("sbaCertified8aJointVenture")]
    public string? SbaCertified8aJointVenture { get; init; }

    [JsonPropertyName("selfCertifiedHubZoneJointVenture")]
    public string? SelfCertifiedHubZoneJointVenture { get; init; }

    [JsonPropertyName("sbaCertifiedSmallDisadvantagedBusiness")]
    public string? SbaCertifiedSmallDisadvantagedBusiness { get; init; }

    [JsonPropertyName("sbaCertifiedHubZoneFirm")]
    public string? SbaCertifiedHubZoneFirm { get; init; }

    [JsonPropertyName("sbaCertifiedEconomicallyDisadvantagedWomenOwnedSmallBusiness")]
    public string? SbaCertifiedEconomicallyDisadvantagedWomenOwnedSmallBusiness { get; init; }

    [JsonPropertyName("selfCertifiedSmallDisadvantagedBusiness")]
    public string? SelfCertifiedSmallDisadvantagedBusiness { get; init; }

    [JsonPropertyName("dotCertifiedDisadvantagedBusinessEnterprise")]
    public string? DotCertifiedDisadvantagedBusinessEnterprise { get; init; }

    [JsonPropertyName("sbaCertifiedWomenOwnedSmallBusiness")]
    public string? SbaCertifiedWomenOwnedSmallBusiness { get; init; }

}
