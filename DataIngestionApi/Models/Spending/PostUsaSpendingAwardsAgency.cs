using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsAgency
{
    [Required]
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [Required]
    [JsonPropertyName("tier")]
    public required string Tier { get; init; }

    [Required]
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("toptier_name")]
    public string? ToptierName { get; init; }
}
