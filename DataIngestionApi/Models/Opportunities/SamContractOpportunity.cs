using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractOpportunity
{
    [JsonPropertyName("noticeId")]
    public string? NoticeId { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("solicitationNumber")]
    public string? SolicitationNumber { get; init; }

    [JsonPropertyName("fullParentPathName")]
    public string? FullParentPathName { get; init; }

    [JsonPropertyName("fullParentPathCode")]
    public string? FullParentPathCode { get; init; }

    [JsonPropertyName("department")]
    public string? Department { get; init; }

    [JsonPropertyName("subTier")]
    public string? SubTier { get; init; }

    [JsonPropertyName("office")]
    public string? Office { get; init; }

    [JsonPropertyName("postedDate")]
    public string? PostedDate { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("baseType")]
    public string? BaseType { get; init; }

    [JsonPropertyName("archiveType")]
    public string? ArchiveType { get; init; }

    [JsonPropertyName("archiveDate")]
    public string? ArchiveDate { get; init; }

    [JsonPropertyName("typeOfSetAsideDescription")]
    public string? TypeOfSetAsideDescription { get; init; }

    [JsonPropertyName("typeOfSetAside")]
    public string? TypeOfSetAside { get; init; }

    [JsonPropertyName("setAside")]
    public string? SetAside { get; init; }

    [JsonPropertyName("setAsideCode")]
    public string? SetAsideCode { get; init; }

    [JsonPropertyName("responseDeadLine")]
    public string? ResponseDeadline { get; init; }

    [JsonPropertyName("naicsCode")]
    public string? NaicsCode { get; init; }

    [JsonPropertyName("classificationCode")]
    public string? ClassificationCode { get; init; }

    [JsonPropertyName("active")]
    public string? Active { get; init; }

    [JsonPropertyName("award")]
    public SamOpportunityAward? Award { get; init; }

    [JsonPropertyName("pointOfContact")]
    public IReadOnlyList<SamOpportunityPointOfContact>? PointOfContact { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("organizationType")]
    public string? OrganizationType { get; init; }

    [JsonPropertyName("officeAddress")]
    public SamOpportunityOfficeAddress? OfficeAddress { get; init; }

    [JsonPropertyName("placeOfPerformance")]
    public SamOpportunityPlaceOfPerformance? PlaceOfPerformance { get; init; }

    [JsonPropertyName("additionalInfoLink")]
    public string? AdditionalInfoLink { get; init; }

    [JsonPropertyName("uiLink")]
    public string? UiLink { get; init; }

    [JsonPropertyName("links")]
    public IReadOnlyList<SamOpportunityLink>? Links { get; init; }

    [JsonPropertyName("resourceLinks")]
    public IReadOnlyList<string>? ResourceLinks { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
