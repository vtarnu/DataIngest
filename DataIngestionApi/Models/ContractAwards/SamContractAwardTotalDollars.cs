using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardTotalDollars
{
    [JsonPropertyName("totalActionObligation")]
    public string? TotalActionObligation { get; init; }

    [JsonPropertyName("totalBaseAndExercisedOptionsValue")]
    public string? TotalBaseAndExercisedOptionsValue { get; init; }

    [JsonPropertyName("totalBaseAndAllOptionsValue")]
    public string? TotalBaseAndAllOptionsValue { get; init; }

    [JsonPropertyName("totalNonGovernmentDollars")]
    public string? TotalNonGovernmentDollars { get; init; }

}
