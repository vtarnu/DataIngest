using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsResponse
{
    [JsonPropertyName("spending_level")]
    public string SpendingLevel { get; init; } = "awards";

    [JsonPropertyName("limit")]
    public int Limit { get; init; }

    [JsonPropertyName("results")]
    public IReadOnlyList<Dictionary<string, JsonElement>> Results { get; init; } = [];

    [JsonPropertyName("page_metadata")]
    public PostUsaSpendingAwardsPageMetadata? PageMetadata { get; init; }

    [JsonPropertyName("messages")]
    public IReadOnlyList<string>? Messages { get; init; }
}
