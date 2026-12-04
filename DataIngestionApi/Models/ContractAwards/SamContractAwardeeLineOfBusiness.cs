using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeLineOfBusiness
{
    [JsonPropertyName("communityDevelopmentCorporation")]
    public string? CommunityDevelopmentCorporation { get; init; }

    [JsonPropertyName("domesticShelter")]
    public string? DomesticShelter { get; init; }

    [JsonPropertyName("educationalInstitution")]
    public string? EducationalInstitution { get; init; }

    [JsonPropertyName("foundation")]
    public string? Foundation { get; init; }

    [JsonPropertyName("hospital")]
    public string? Hospital { get; init; }

    [JsonPropertyName("manufacturerOfGoods")]
    public string? ManufacturerOfGoods { get; init; }

    [JsonPropertyName("veterinaryHospital")]
    public string? VeterinaryHospital { get; init; }

    [JsonPropertyName("hispanicServicingInstitution")]
    public string? HispanicServicingInstitution { get; init; }

}
