using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardFundingInformation
{
    [JsonPropertyName("fundingDepartment")]
    public SamContractAwardsCodeName? FundingDepartment { get; init; }

    [JsonPropertyName("fundingSubtier")]
    public SamContractAwardsCodeName? FundingSubtier { get; init; }

    [JsonPropertyName("fundingOffice")]
    public SamContractAwardsCodeName? FundingOffice { get; init; }

    [JsonPropertyName("foreignFunding")]
    public SamContractAwardsCodeName? ForeignFunding { get; init; }

}
