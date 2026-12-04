using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardFederalOrganization
{
    [JsonPropertyName("contractingInformation")]
    public SamContractAwardOrganizationInformation? ContractingInformation { get; init; }

    [JsonPropertyName("fundingInformation")]
    public SamContractAwardFundingInformation? FundingInformation { get; init; }

}
