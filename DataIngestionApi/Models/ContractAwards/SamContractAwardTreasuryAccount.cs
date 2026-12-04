using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardTreasuryAccount
{
    [JsonPropertyName("agencyIdentifier")]
    public string? AgencyIdentifier { get; init; }

    [JsonPropertyName("mainAccountCode")]
    public string? MainAccountCode { get; init; }

    [JsonPropertyName("subAccountCode")]
    public string? SubAccountCode { get; init; }

    [JsonPropertyName("subLevelPrefixCode")]
    public string? SubLevelPrefixCode { get; init; }

    [JsonPropertyName("allocationTransferAgencyIdentifier")]
    public string? AllocationTransferAgencyIdentifier { get; init; }

    [JsonPropertyName("beginningPeriodOfAvailability")]
    public string? BeginningPeriodOfAvailability { get; init; }

    [JsonPropertyName("endingPeriodOfAvailability")]
    public string? EndingPeriodOfAvailability { get; init; }

    [JsonPropertyName("obligatedAmountTAS")]
    public string? ObligatedAmountTas { get; init; }

    [JsonPropertyName("availabilityType")]
    public SamContractAwardsCodeName? AvailabilityType { get; init; }

}
