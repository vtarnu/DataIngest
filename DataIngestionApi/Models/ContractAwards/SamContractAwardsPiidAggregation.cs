using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardsPiidAggregation
{
    [JsonPropertyName("awardFamilySummary")]
    public SamContractAwardsAwardFamilySummary? AwardFamilySummary { get; init; }

    [JsonPropertyName("referencingDosOrBpaCallsSummary")]
    public SamContractAwardsReferencingDosOrBpaCallsSummary? ReferencingDosOrBpaCallsSummary { get; init; }

    [JsonPropertyName("bpaSummary")]
    public SamContractAwardsBpaSummary? BpaSummary { get; init; }

    [JsonPropertyName("bpaCallSummary")]
    public SamContractAwardsBpaCallSummary? BpaCallSummary { get; init; }

}
