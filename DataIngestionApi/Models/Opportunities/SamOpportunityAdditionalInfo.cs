using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamOpportunityAdditionalInfo
{
    [JsonPropertyName("content")]
    public string? Content { get; init; }
}
