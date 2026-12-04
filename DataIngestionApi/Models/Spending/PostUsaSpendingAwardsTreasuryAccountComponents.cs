using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsTreasuryAccountComponents
{
    [JsonPropertyName("ata")]
    public string? Ata { get; init; }

    [Required]
    [JsonPropertyName("aid")]
    public required string Aid { get; init; }

    [JsonPropertyName("bpoa")]
    public string? Bpoa { get; init; }

    [JsonPropertyName("epoa")]
    public string? Epoa { get; init; }

    [JsonPropertyName("a")]
    public string? AvailabilityTypeCode { get; init; }

    [Required]
    [JsonPropertyName("main")]
    public required string Main { get; init; }

    [JsonPropertyName("sub")]
    public string? Sub { get; init; }
}
