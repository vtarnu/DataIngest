using System.ComponentModel.DataAnnotations;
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

    [Range(1, 100)]
    [JsonPropertyName("limit")]
    public int Limit { get; init; } = 100;
}

public sealed class PostUsaSpendingAwardsFilters
{
    [Required]
    [MinLength(1)]
    [JsonPropertyName("naics_codes")]
    public required IReadOnlyList<string> NaicsCodes { get; init; }
}
