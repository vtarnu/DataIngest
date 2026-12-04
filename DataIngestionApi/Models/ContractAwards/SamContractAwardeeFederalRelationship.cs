using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeFederalRelationship
{
    [JsonPropertyName("contracts")]
    public string? Contracts { get; init; }

    [JsonPropertyName("federalassistanceawards")]
    public string? FederalAssistanceAwards { get; init; }

    [JsonPropertyName("allawards")]
    public string? AllAwards { get; init; }

}
