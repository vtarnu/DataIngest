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
    public IReadOnlyList<ContractOpportunity> OpportunitiesData { get; init; } = [];
}

public sealed class ContractOpportunity
{
    [JsonPropertyName("noticeId")]
    public string? NoticeId { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("solicitationNumber")]
    public string? SolicitationNumber { get; init; }

    [JsonPropertyName("department")]
    public string? Department { get; init; }

    [JsonPropertyName("subTier")]
    public string? SubTier { get; init; }

    [JsonPropertyName("office")]
    public string? Office { get; init; }

    [JsonPropertyName("fullParentPathName")]
    public string? FullParentPathName { get; init; }

    [JsonPropertyName("fullParentPathCode")]
    public string? FullParentPathCode { get; init; }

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

    [JsonPropertyName("responseDeadLine")]
    public string? ResponseDeadline { get; init; }

    [JsonPropertyName("naicsCode")]
    public string? NaicsCode { get; init; }

    [JsonPropertyName("classificationCode")]
    public string? ClassificationCode { get; init; }

    [JsonPropertyName("active")]
    public string? Active { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("organizationType")]
    public string? OrganizationType { get; init; }

    [JsonPropertyName("uiLink")]
    public string? UiLink { get; init; }

    [JsonPropertyName("resourceLinks")]
    public IReadOnlyList<string> ResourceLinks { get; init; } = [];
}
