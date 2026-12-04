using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeData
{
    [JsonPropertyName("far41102Exception")]
    public SamContractAwardsCodeName? Far41102Exception { get; init; }

    [JsonPropertyName("awardeeHeader")]
    public SamContractAwardeeHeader? AwardeeHeader { get; init; }

    [JsonPropertyName("awardeeUEIInformation")]
    public SamContractAwardeeUeiInformation? AwardeeUeiInformation { get; init; }

    [JsonPropertyName("awardeeLocation")]
    public SamContractAwardeeLocation? AwardeeLocation { get; init; }

    [JsonPropertyName("awardeeAlternateSiteCode")]
    public string? AwardeeAlternateSiteCode { get; init; }

    [JsonPropertyName("awardeeRegistrationDetails")]
    public SamContractAwardeeRegistrationDetails? AwardeeRegistrationDetails { get; init; }

    [JsonPropertyName("awardeeBusinessTypes")]
    public SamContractAwardeeBusinessTypes? AwardeeBusinessTypes { get; init; }

    [JsonPropertyName("socioEconomicData")]
    public SamContractAwardeeSocioEconomicData? SocioEconomicData { get; init; }

    [JsonPropertyName("lineOfBusiness")]
    public SamContractAwardeeLineOfBusiness? LineOfBusiness { get; init; }

    [JsonPropertyName("relationshipWithFederalGovernment")]
    public SamContractAwardeeFederalRelationship? RelationshipWithFederalGovernment { get; init; }

    [JsonPropertyName("otherGovernmentalEntities")]
    public SamContractAwardeeOtherGovernmentalEntities? OtherGovernmentalEntities { get; init; }

    [JsonPropertyName("organizationFactors")]
    public SamContractAwardeeOrganizationFactors? OrganizationFactors { get; init; }

    [JsonPropertyName("educationalEntities")]
    public SamContractAwardeeEducationalEntities? EducationalEntities { get; init; }

    [JsonPropertyName("certifications")]
    public SamContractAwardeeCertifications? Certifications { get; init; }

    [JsonPropertyName("consortia")]
    public SamContractAwardConsortia? Consortia { get; init; }

}
