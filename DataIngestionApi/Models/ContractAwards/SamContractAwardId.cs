using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardId
{
    [JsonPropertyName("subtier")]
    public SamContractAwardsCodeName? Subtier { get; init; }

    [JsonPropertyName("piid")]
    public string? Piid { get; init; }

    [JsonPropertyName("modificationNumber")]
    public string? ModificationNumber { get; init; }

    [JsonPropertyName("transactionNumber")]
    public string? TransactionNumber { get; init; }

    [JsonPropertyName("referencedIDVSubtier")]
    public SamContractAwardsCodeName? ReferencedIdvSubtier { get; init; }

    [JsonPropertyName("referencedIDVPiid")]
    public string? ReferencedIdvPiid { get; init; }

    [JsonPropertyName("referencedIDVModificationNumber")]
    public string? ReferencedIdvModificationNumber { get; init; }

    [JsonPropertyName("reasonForModification")]
    public SamContractAwardsCodeName? ReasonForModification { get; init; }

}
