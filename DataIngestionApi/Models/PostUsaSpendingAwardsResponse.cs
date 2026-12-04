using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsResponse
{
    [JsonPropertyName("results")]
    public IReadOnlyList<Dictionary<string, JsonElement>> Results { get; init; } = [];

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    [JsonPropertyName("page_metadata")]
    public PostUsaSpendingAwardsPageMetadata? PageMetadata { get; init; }
}

public sealed class PostUsaSpendingAwardsPageMetadata
{
    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("hasNext")]
    public bool? HasNext { get; init; }

    [JsonPropertyName("hasPrevious")]
    public bool? HasPrevious { get; init; }

    [JsonPropertyName("next")]
    public int? Next { get; init; }

    [JsonPropertyName("current")]
    public int? Current { get; init; }

    [JsonPropertyName("previous")]
    public int? Previous { get; init; }

    [JsonPropertyName("total")]
    public int? Total { get; init; }

    [JsonPropertyName("last")]
    public int? Last { get; init; }
}
