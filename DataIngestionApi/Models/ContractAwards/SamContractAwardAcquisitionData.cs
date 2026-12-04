using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardAcquisitionData
{
    [JsonPropertyName("typeOfContractPricing")]
    public SamContractAwardsCodeName? TypeOfContractPricing { get; init; }

    [JsonPropertyName("multiyearContract")]
    public string? MultiyearContract { get; init; }

    [JsonPropertyName("majorProgramCode")]
    public string? MajorProgramCode { get; init; }

    [JsonPropertyName("programAcronym")]
    public string? ProgramAcronym { get; init; }

    [JsonPropertyName("nationalInterestAction")]
    public SamContractAwardsCodeName? NationalInterestAction { get; init; }

    [JsonPropertyName("performanceBasedServiceContract")]
    public SamContractAwardsCodeName? PerformanceBasedServiceContract { get; init; }

    [JsonPropertyName("consolidatedContract")]
    public SamContractAwardsCodeName? ConsolidatedContract { get; init; }

    [JsonPropertyName("typeOfIdc")]
    public SamContractAwardsCodeName? TypeOfIdc { get; init; }

    [JsonPropertyName("multipleOrSingleAwardIdc")]
    public SamContractAwardsCodeName? MultipleOrSingleAwardIdc { get; init; }

    [JsonPropertyName("reasonForInterAgencyContracting")]
    public SamContractAwardsCodeName? ReasonForInterAgencyContracting { get; init; }

    [JsonPropertyName("contractFinancing")]
    public SamContractAwardsCodeName? ContractFinancing { get; init; }

}
