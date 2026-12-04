using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeBusinessTypes
{
    [JsonPropertyName("isUsFederalGovernment")]
    public SamContractAwardFederalGovernmentType? IsUsFederalGovernment { get; init; }

    [JsonPropertyName("usStateGovernment")]
    public string? UsStateGovernment { get; init; }

    [JsonPropertyName("foreignGovernment")]
    public string? ForeignGovernment { get; init; }

    [JsonPropertyName("usTribalGovernment")]
    public string? UsTribalGovernment { get; init; }

    [JsonPropertyName("communityDevelopmentCorporationOwnedConcern")]
    public string? CommunityDevelopmentCorporationOwnedConcern { get; init; }

    [JsonPropertyName("isUsLocalGovernment")]
    public SamContractAwardLocalGovernmentType? IsUsLocalGovernment { get; init; }

    [JsonPropertyName("usGovernmentEntity")]
    public string? UsGovernmentEntity { get; init; }

    [JsonPropertyName("laborSurplusAreaFirm")]
    public string? LaborSurplusAreaFirm { get; init; }

    [JsonPropertyName("businessOrOrganization")]
    public SamContractAwardBusinessOrOrganization? BusinessOrOrganization { get; init; }

}
