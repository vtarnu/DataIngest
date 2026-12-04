using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardProfitStructure
{
    [JsonPropertyName("forProfitOrganization")]
    public string? ForProfitOrganization { get; init; }

    [JsonPropertyName("nonProfitOrganization")]
    public string? NonProfitOrganization { get; init; }

    [JsonPropertyName("otherNotForProfitOrganization")]
    public string? OtherNotForProfitOrganization { get; init; }

}
