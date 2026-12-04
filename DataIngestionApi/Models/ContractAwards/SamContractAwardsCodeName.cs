using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

[JsonConverter(typeof(SamContractAwardsCodeNameConverter))]
public sealed class SamContractAwardsCodeName
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }

}
