using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeUeiInformation
{
    [JsonPropertyName("uniqueEntityId")]
    public string? UniqueEntityId { get; init; }

    [JsonPropertyName("cageCode")]
    public string? CageCode { get; init; }

    [JsonPropertyName("awardeeImmediateParentUEI")]
    public string? AwardeeImmediateParentUei { get; init; }

    [JsonPropertyName("awardeeImmediateParentName")]
    public string? AwardeeImmediateParentName { get; init; }

    [JsonPropertyName("awardeeDomesticParentUEI")]
    public string? AwardeeDomesticParentUei { get; init; }

    [JsonPropertyName("awardeeDomesticParentName")]
    public string? AwardeeDomesticParentName { get; init; }

    [JsonPropertyName("awardeeUltimateParentUniqueEntityId")]
    public string? AwardeeUltimateParentUniqueEntityId { get; init; }

    [JsonPropertyName("awardeeUltimateParentName")]
    public string? AwardeeUltimateParentName { get; init; }

}
