using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeHeader
{
    [JsonPropertyName("awardeeName")]
    public string? AwardeeName { get; init; }

    [JsonPropertyName("awardeeAlternateName")]
    public string? AwardeeAlternateName { get; init; }

    [JsonPropertyName("legalBusinessName")]
    public string? LegalBusinessName { get; init; }

    [JsonPropertyName("awardeeNameFromContract")]
    public string? AwardeeNameFromContract { get; init; }

    [JsonPropertyName("awardeeDoingBusinessAsName")]
    public string? AwardeeDoingBusinessAsName { get; init; }

    [JsonPropertyName("awardeeEnabled")]
    public string? AwardeeEnabled { get; init; }

}
