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
