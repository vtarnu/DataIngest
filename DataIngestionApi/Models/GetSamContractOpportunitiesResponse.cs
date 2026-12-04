using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class GetSamContractOpportunitiesResponse
{
    [JsonPropertyName("totalRecords")]
    public int TotalRecords { get; init; }

    [JsonPropertyName("limit")]
    public int Limit { get; init; }

    [JsonPropertyName("offset")]
    public int Offset { get; init; }

    [JsonPropertyName("opportunitiesData")]
    public IReadOnlyList<SamContractOpportunity> OpportunitiesData { get; init; } = [];

    [JsonPropertyName("links")]
    public IReadOnlyList<SamOpportunityLink>? Links { get; init; }
}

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

public sealed class SamOpportunityAward
{
    [JsonPropertyName("date")]
    public DateTime? Date { get; init; }

    [JsonPropertyName("number")]
    public string? Number { get; init; }

    [JsonPropertyName("amount")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal? Amount { get; init; }

    [JsonPropertyName("awardee")]
    public SamOpportunityAwardee? Awardee { get; init; }
}

public sealed class SamOpportunityAwardee
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("ueiSAM")]
    public string? UeiSam { get; init; }

    [JsonPropertyName("location")]
    public SamOpportunityAddress? Location { get; init; }
}

public sealed class SamOpportunityPointOfContact
{
    [JsonPropertyName("fax")]
    public string? Fax { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("phone")]
    public string? Phone { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("fullName")]
    public string? FullName { get; init; }

    [JsonPropertyName("additionalInfo")]
    public IReadOnlyList<SamOpportunityAdditionalInfo>? AdditionalInfo { get; init; }
}

public sealed class SamOpportunityAdditionalInfo
{
    [JsonPropertyName("content")]
    public string? Content { get; init; }
}

public sealed class SamOpportunityOfficeAddress
{
    [JsonPropertyName("zipcode")]
    public string? ZipCode { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }
}

public sealed class SamOpportunityPlaceOfPerformance : SamOpportunityAddress
{
}

public class SamOpportunityAddress
{
    [JsonPropertyName("streetAddress")]
    public string? StreetAddress { get; init; }

    [JsonPropertyName("streetAddress2")]
    public string? StreetAddress2 { get; init; }

    [JsonPropertyName("city")]
    public SamOpportunityCodeName? City { get; init; }

    [JsonPropertyName("state")]
    public SamOpportunityCodeName? State { get; init; }

    [JsonPropertyName("country")]
    public SamOpportunityCodeName? Country { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }
}

public sealed class SamOpportunityCodeName
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("state")]
    public SamOpportunityCodeName? State { get; init; }
}

public sealed class SamOpportunityLink
{
    [JsonPropertyName("rel")]
    public string? Rel { get; init; }

    [JsonPropertyName("href")]
    public string? Href { get; init; }

    [JsonPropertyName("hreflang")]
    public string? HrefLang { get; init; }

    [JsonPropertyName("media")]
    public string? Media { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("deprecation")]
    public string? Deprecation { get; init; }
}
