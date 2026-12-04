using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsTimePeriod
{
    [Required]
    [JsonPropertyName("start_date")]
    public required string StartDate { get; init; }

    [Required]
    [JsonPropertyName("end_date")]
    public required string EndDate { get; init; }

    [JsonPropertyName("date_type")]
    public string? DateType { get; init; }
}
