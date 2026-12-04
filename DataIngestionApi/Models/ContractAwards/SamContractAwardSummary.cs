using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardSummary
{
    [JsonPropertyName("contractId")]
    public SamContractAwardId? ContractId { get; init; }

    [JsonPropertyName("oldContractId")]
    public SamContractAwardOldContractId? OldContractId { get; init; }

    [JsonPropertyName("coreData")]
    public SamContractAwardCoreData? CoreData { get; init; }

    [JsonPropertyName("awardDetails")]
    public SamContractAwardDetails? AwardDetails { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }

}
