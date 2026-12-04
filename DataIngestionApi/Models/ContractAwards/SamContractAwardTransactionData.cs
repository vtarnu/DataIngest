using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardTransactionData
{
    [JsonPropertyName("status")]
    public SamContractAwardsCodeName? Status { get; init; }

    [JsonPropertyName("version")]
    public string? Version { get; init; }

    [JsonPropertyName("createdBy")]
    public string? CreatedBy { get; init; }

    [JsonPropertyName("createdDate")]
    public string? CreatedDate { get; init; }

    [JsonPropertyName("lastModifiedBy")]
    public string? LastModifiedBy { get; init; }

    [JsonPropertyName("lastModifiedDate")]
    public string? LastModifiedDate { get; init; }

    [JsonPropertyName("approvedBy")]
    public string? ApprovedBy { get; init; }

    [JsonPropertyName("approvedDate")]
    public string? ApprovedDate { get; init; }

    [JsonPropertyName("closedBy")]
    public string? ClosedBy { get; init; }

    [JsonPropertyName("closedDate")]
    public string? ClosedDate { get; init; }

    [JsonPropertyName("closedStatus")]
    public string? ClosedStatus { get; init; }

}
