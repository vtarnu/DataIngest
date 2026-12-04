using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardCoreData
{
    [JsonPropertyName("coreVersionId")]
    public string? CoreVersionId { get; init; }

    [JsonPropertyName("solicitationId")]
    public string? SolicitationId { get; init; }

    [JsonPropertyName("solicitationDate")]
    public string? SolicitationDate { get; init; }

    [JsonPropertyName("awardOrIDV")]
    public string? AwardOrIdv { get; init; }

    [JsonPropertyName("awardOrIDVType")]
    public SamContractAwardsCodeName? AwardOrIdvType { get; init; }

    [JsonPropertyName("initiative")]
    public SamContractAwardsCodeName? Initiative { get; init; }

    [JsonPropertyName("federalOrganization")]
    public SamContractAwardFederalOrganization? FederalOrganization { get; init; }

    [JsonPropertyName("acquisitionData")]
    public SamContractAwardAcquisitionData? AcquisitionData { get; init; }

    [JsonPropertyName("legislativeMandates")]
    public SamContractAwardLegislativeMandates? LegislativeMandates { get; init; }

    [JsonPropertyName("principalPlaceOfPerformance")]
    public SamContractAwardPlaceOfPerformance? PrincipalPlaceOfPerformance { get; init; }

    [JsonPropertyName("productOrServiceInformation")]
    public SamContractAwardProductOrServiceInformation? ProductOrServiceInformation { get; init; }

    [JsonPropertyName("competitionInformation")]
    public SamContractAwardCompetitionInformation? CompetitionInformation { get; init; }

    [JsonPropertyName("acquisitionMarketingData")]
    public SamContractAwardAcquisitionMarketingData? AcquisitionMarketingData { get; init; }

    [JsonPropertyName("preferenceProgramsInformation")]
    public SamContractAwardPreferenceProgramsInformation? PreferenceProgramsInformation { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }

}
