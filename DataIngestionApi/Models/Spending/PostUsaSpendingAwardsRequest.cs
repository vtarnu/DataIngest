using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsRequest
{
    [Required]
    [JsonPropertyName("filters")]
    public required PostUsaSpendingAwardsFilters Filters { get; init; }

    [Required]
    [MinLength(1)]
    [JsonPropertyName("fields")]
    public required IReadOnlyList<string> Fields { get; init; }

    [Range(1, int.MaxValue)]
    [JsonPropertyName("page")]
    public int Page { get; init; } = 1;

    [Range(1, int.MaxValue)]
    [JsonPropertyName("limit")]
    public int Limit { get; init; } = 10;

    [RegularExpression("^(asc|desc)$")]
    [JsonPropertyName("order")]
    public string Order { get; init; } = "desc";

    [JsonPropertyName("sort")]
    public string? Sort { get; init; }

    [JsonPropertyName("subawards")]
    public bool Subawards { get; init; }

    [JsonPropertyName("last_record_unique_id")]
    public long? LastRecordUniqueId { get; init; }

    [JsonPropertyName("last_record_sort_value")]
    public string? LastRecordSortValue { get; init; }

    [RegularExpression("^(awards|subawards)$")]
    [JsonPropertyName("spending_level")]
    public string SpendingLevel { get; init; } = "awards";
}
