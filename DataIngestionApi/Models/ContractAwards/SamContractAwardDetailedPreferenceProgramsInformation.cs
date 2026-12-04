using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDetailedPreferenceProgramsInformation
{
    [JsonPropertyName("contractingOfficerBusinessSizeDetermination")]
    public IReadOnlyList<SamContractAwardsCodeName>? ContractingOfficerBusinessSizeDetermination { get; init; }

    [JsonPropertyName("idvContractingOfficerBusinessSizeDetermination")]
    public SamContractAwardsCodeName? IdvContractingOfficerBusinessSizeDetermination { get; init; }

    [JsonPropertyName("contractingOfficerBusinessSizeDeterminationSource")]
    public SamContractAwardsCodeName? ContractingOfficerBusinessSizeDeterminationSource { get; init; }

    [JsonPropertyName("subcontractPlan")]
    public SamContractAwardsCodeName? SubcontractPlan { get; init; }

    [JsonPropertyName("reasonNotAwardedToSmallDisadvantagedBusiness")]
    public SamContractAwardsCodeName? ReasonNotAwardedToSmallDisadvantagedBusiness { get; init; }

    [JsonPropertyName("reasonNotAwardedToSmallBusiness")]
    public SamContractAwardsCodeName? ReasonNotAwardedToSmallBusiness { get; init; }

}
