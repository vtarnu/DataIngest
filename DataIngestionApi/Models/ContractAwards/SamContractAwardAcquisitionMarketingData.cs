using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardAcquisitionMarketingData
{
    [JsonPropertyName("whoCanUse")]
    public SamContractAwardsCodeName? WhoCanUse { get; init; }

    [JsonPropertyName("emailAddress")]
    public string? EmailAddress { get; init; }

}
