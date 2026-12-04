using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsPageMetadata
{
    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("hasNext")]
    public bool HasNext { get; init; }

    [JsonPropertyName("last_record_unique_id")]
    public long? LastRecordUniqueId { get; init; }

    [JsonPropertyName("last_record_sort_value")]
    public string? LastRecordSortValue { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}
