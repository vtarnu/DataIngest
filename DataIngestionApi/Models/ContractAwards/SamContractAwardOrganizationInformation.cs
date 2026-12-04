using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardOrganizationInformation
{
    [JsonPropertyName("contractingDepartment")]
    public SamContractAwardsCodeName? ContractingDepartment { get; init; }

    [JsonPropertyName("contractingSubtier")]
    public SamContractAwardsCodeName? ContractingSubtier { get; init; }

    [JsonPropertyName("contractingOffice")]
    public SamContractAwardOffice? ContractingOffice { get; init; }

}
