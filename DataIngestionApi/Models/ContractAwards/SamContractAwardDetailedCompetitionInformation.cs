using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDetailedCompetitionInformation
{
    [JsonPropertyName("extentCompeted")]
    public SamContractAwardsCodeName? ExtentCompeted { get; init; }

    [JsonPropertyName("solicitationProcedures")]
    public SamContractAwardsCodeName? SolicitationProcedures { get; init; }

    [JsonPropertyName("typeOfSetAside")]
    public SamContractAwardsCodeName? TypeOfSetAside { get; init; }

    [JsonPropertyName("sbirSTTR")]
    public SamContractAwardsCodeName? SbirSttr { get; init; }

    [JsonPropertyName("statutoryExceptionToFairOpportunity")]
    public SamContractAwardsCodeName? StatutoryExceptionToFairOpportunity { get; init; }

    [JsonPropertyName("otherThanFullAndOpenCompetition")]
    public SamContractAwardsCodeName? OtherThanFullAndOpenCompetition { get; init; }

    [JsonPropertyName("localAreaSetAside")]
    public SamContractAwardsCodeName? LocalAreaSetAside { get; init; }

    [JsonPropertyName("a76Action")]
    public SamContractAwardsCodeName? A76Action { get; init; }

    [JsonPropertyName("sourceSelectionProcess")]
    public SamContractAwardsCodeName? SourceSelectionProcess { get; init; }

    [JsonPropertyName("preAwardSynopsisRequirement")]
    public SamContractAwardsCodeName? PreAwardSynopsisRequirement { get; init; }

    [JsonPropertyName("smallBusinessCompetitivenessDemonstrationProgram")]
    public SamContractAwardsCodeName? SmallBusinessCompetitivenessDemonstrationProgram { get; init; }

    [JsonPropertyName("commercialProductsAndServicesAcquisitionProcedures")]
    public SamContractAwardsCodeName? CommercialProductsAndServicesAcquisitionProcedures { get; init; }

    [JsonPropertyName("commercialItemTestProgram")]
    public SamContractAwardsCodeName? CommercialItemTestProgram { get; init; }

    [JsonPropertyName("extentCompetedForReferencedIdv")]
    public SamContractAwardsCodeName? ExtentCompetedForReferencedIdv { get; init; }

    [JsonPropertyName("evaluatedPreference")]
    public SamContractAwardsCodeName? EvaluatedPreference { get; init; }

    [JsonPropertyName("idvTypeOfSetAside")]
    public SamContractAwardsCodeName? IdvTypeOfSetAside { get; init; }

    [JsonPropertyName("typeOfSetAsideSource")]
    public SamContractAwardsCodeName? TypeOfSetAsideSource { get; init; }

    [JsonPropertyName("idvNumberOfOffersReceived")]
    public string? IdvNumberOfOffersReceived { get; init; }

    [JsonPropertyName("numberOfOffersReceived")]
    public string? NumberOfOffersReceived { get; init; }

    [JsonPropertyName("numberOfOffersSource")]
    public SamContractAwardsCodeName? NumberOfOffersSource { get; init; }

    [JsonPropertyName("contractOpportunitiesNotice")]
    public SamContractAwardsCodeName? ContractOpportunitiesNotice { get; init; }

    [JsonPropertyName("typeOfAgreement")]
    public SamContractAwardsCodeName? TypeOfAgreement { get; init; }

    [JsonPropertyName("nonTraditionalGovernmentEntityParticipation")]
    public SamContractAwardsCodeName? NonTraditionalGovernmentEntityParticipation { get; init; }

    [JsonPropertyName("alternativeAdvertising")]
    public SamContractAwardsCodeName? AlternativeAdvertising { get; init; }

    [JsonPropertyName("synopsisWaiverException")]
    public SamContractAwardsCodeName? SynopsisWaiverException { get; init; }

}
