using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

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
