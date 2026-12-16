using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class GrantsGovSearchRequest
{
    [JsonPropertyName("rows")]
    public int Rows { get; init; } = 1000;

    [JsonPropertyName("startRecordNum")]
    public int StartRecordNum { get; init; }

    [JsonPropertyName("keyword")]
    public string Keyword { get; init; } = string.Empty;

    [JsonPropertyName("oppNum")]
    public string OpportunityNumber { get; init; } = string.Empty;

    [JsonPropertyName("eligibilities")]
    public string Eligibilities { get; init; } = string.Empty;

    [JsonPropertyName("agencies")]
    public string Agencies { get; init; } = string.Empty;

    [JsonPropertyName("oppStatuses")]
    public string OpportunityStatuses { get; init; } = "posted";

    [JsonPropertyName("aln")]
    public string AssistanceListingNumber { get; init; } = string.Empty;

    [JsonPropertyName("fundingCategories")]
    public string FundingCategories { get; init; } = string.Empty;
}

/// <summary>Contains one complete search response page returned by Grants.gov.</summary>
public sealed class GrantsGovSearchResponse
{
    [JsonPropertyName("errorcode")]
    public int ErrorCode { get; init; }

    [JsonPropertyName("msg")]
    public string? Message { get; init; }

    [JsonPropertyName("data")]
    public GrantsGovSearchData? Data { get; init; }
}

/// <summary>Contains search page metadata and the returned opportunity matches.</summary>
public sealed class GrantsGovSearchData
{
    [JsonPropertyName("hitCount")]
    public int HitCount { get; init; }

    [JsonPropertyName("startRecord")]
    public int StartRecord { get; init; }

    [JsonPropertyName("oppHits")]
    public IReadOnlyList<GrantsGovOpportunityHit> Opportunities { get; init; } = [];
}

/// <summary>Represents one opportunity as returned by the Grants.gov search endpoint.</summary>
public sealed class GrantsGovOpportunityHit
{
    [JsonPropertyName("id")]
    public long Id { get; init; }

    [JsonPropertyName("number")]
    public string? Number { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("agencyCode")]
    public string? AgencyCode { get; init; }

    [JsonPropertyName("agencyName")]
    public string? AgencyName { get; init; }

    [JsonPropertyName("openDate")]
    public string? OpenDate { get; init; }

    [JsonPropertyName("closeDate")]
    public string? CloseDate { get; init; }

    [JsonPropertyName("oppStatus")]
    public string? OpportunityStatus { get; init; }

    [JsonPropertyName("docType")]
    public string? DocumentType { get; init; }

    [JsonPropertyName("alnist")]
    public IReadOnlyList<string>? AssistanceListings { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

public sealed class GrantsGovFetchRequest
{
    [JsonPropertyName("opportunityId")]
    public long OpportunityId { get; init; }
}

/// <summary>Contains the complete detail response returned by Grants.gov for one opportunity.</summary>
public sealed class GrantsGovFetchResponse
{
    [JsonPropertyName("errorcode")]
    public int ErrorCode { get; init; }

    [JsonPropertyName("msg")]
    public string? Message { get; init; }

    [JsonPropertyName("data")]
    public JsonElement Data { get; init; }
}

public sealed record GrantsGovOpportunityDetails(
    string? OpportunityNumber,
    string? Status,
    decimal? AwardFloor,
    decimal? AwardCeiling,
    bool? CostSharing,
    string EligibleApplicantTypesJson,
    string FundingInstrumentsJson,
    string FundingCategoriesJson,
    string AssistanceListingsJson,
    string DetailJson,
    string SearchContentHash,
    string DetailContentHash);

/// <summary>Summarizes a completed Grants.gov opportunity ingestion run.</summary>
public sealed record GrantsGovIngestionResult(
    int RecordsProcessed,
    int DetailsFetched,
    DateTimeOffset CompletedAtUtc,
    IReadOnlyList<GrantsGovSearchResponse> SearchResponses,
    IReadOnlyList<GrantsGovFetchResponse> DetailResponses);
