using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardContractMarketingData
{
    [JsonPropertyName("websiteUrl")]
    public string? WebsiteUrl { get; init; }

    [JsonPropertyName("individualOrderLimit")]
    public string? IndividualOrderLimit { get; init; }

    [JsonPropertyName("typeOfFeeForUseOfService")]
    public SamContractAwardsCodeName? TypeOfFeeForUseOfService { get; init; }

    [JsonPropertyName("fixedFeeValue")]
    public string? FixedFeeValue { get; init; }

    [JsonPropertyName("feeRangeLowerValue")]
    public string? FeeRangeLowerValue { get; init; }

    [JsonPropertyName("feeRangeUpperValue")]
    public string? FeeRangeUpperValue { get; init; }

    [JsonPropertyName("orderingProcedure")]
    public string? OrderingProcedure { get; init; }

}
