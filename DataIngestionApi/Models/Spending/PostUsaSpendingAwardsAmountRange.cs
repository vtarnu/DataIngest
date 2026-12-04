using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsAmountRange
{
    [JsonPropertyName("lower_bound")]
    public decimal? LowerBound { get; init; }

    [JsonPropertyName("upper_bound")]
    public decimal? UpperBound { get; init; }
}
