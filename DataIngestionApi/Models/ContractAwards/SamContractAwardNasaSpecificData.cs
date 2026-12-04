using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardNasaSpecificData
{
    [JsonPropertyName("offerorsProposalNumber")]
    public string? OfferorsProposalNumber { get; init; }

    [JsonPropertyName("prNumber")]
    public string? PrNumber { get; init; }

    [JsonPropertyName("accessionNumber")]
    public string? AccessionNumber { get; init; }

    [JsonPropertyName("installationUnique")]
    public string? InstallationUnique { get; init; }

    [JsonPropertyName("administrativeCo")]
    public string? AdministrativeCo { get; init; }

    [JsonPropertyName("contractingOfficerCode")]
    public string? ContractingOfficerCode { get; init; }

    [JsonPropertyName("buyerCode")]
    public string? BuyerCode { get; init; }

    [JsonPropertyName("organizationCode")]
    public string? OrganizationCode { get; init; }

    [JsonPropertyName("cotrName")]
    public string? CotrName { get; init; }

    [JsonPropertyName("alternateCOTRName")]
    public string? AlternateCotrName { get; init; }

    [JsonPropertyName("fundedThroughDate")]
    public string? FundedThroughDate { get; init; }

    [JsonPropertyName("contractFundCode")]
    public string? ContractFundCode { get; init; }

    [JsonPropertyName("managementReportingRequirements")]
    public string? ManagementReportingRequirements { get; init; }

    [JsonPropertyName("accountingInstallation")]
    public string? AccountingInstallation { get; init; }

    [JsonPropertyName("fieldOfScienceOrEngineering")]
    public string? FieldOfScienceOrEngineering { get; init; }

    [JsonPropertyName("contractAdministrationsDelegated")]
    public IReadOnlyList<SamContractAwardsCodeName>? ContractAdministrationsDelegated { get; init; }

    [JsonPropertyName("cfdaProgramIdentificationNumber")]
    public SamContractAwardsCodeName? CfdaProgramIdentificationNumber { get; init; }

    [JsonPropertyName("principalInvestigatOrFirstName")]
    public string? PrincipalInvestigatorFirstName { get; init; }

    [JsonPropertyName("principalInvestigatOrMiddleInitial")]
    public string? PrincipalInvestigatorMiddleInitial { get; init; }

    [JsonPropertyName("principalInvestigatOrLastName")]
    public string? PrincipalInvestigatorLastName { get; init; }

    [JsonPropertyName("alternatePrincipalInvestigatorFirstName")]
    public string? AlternatePrincipalInvestigatorFirstName { get; init; }

    [JsonPropertyName("alternatePrincipalInvestigatOrMiddleInitial")]
    public string? AlternatePrincipalInvestigatorMiddleInitial { get; init; }

    [JsonPropertyName("alternatePrincipalInvestigatOrLastName")]
    public string? AlternatePrincipalInvestigatorLastName { get; init; }

    [JsonPropertyName("closeoutPR")]
    public string? CloseoutPr { get; init; }

    [JsonPropertyName("advisoryAssistanceServicesContract")]
    public string? AdvisoryAssistanceServicesContract { get; init; }

    [JsonPropertyName("supportServicesTypeContract")]
    public string? SupportServicesTypeContract { get; init; }

    [JsonPropertyName("newTechnologyOrPatentClause")]
    public string? NewTechnologyOrPatentClause { get; init; }

    [JsonPropertyName("propertyFinancialReporting")]
    public string? PropertyFinancialReporting { get; init; }

    [JsonPropertyName("valueEngineeringClause")]
    public string? ValueEngineeringClause { get; init; }

    [JsonPropertyName("securityCode")]
    public string? SecurityCode { get; init; }

    [JsonPropertyName("isPhysicallyComplete")]
    public string? IsPhysicallyComplete { get; init; }

    [JsonPropertyName("physicalCompletionDate")]
    public string? PhysicalCompletionDate { get; init; }

    [JsonPropertyName("finalInvoicePaidDate")]
    public string? FinalInvoicePaidDate { get; init; }

    [JsonPropertyName("solicitationIssueDate")]
    public string? SolicitationIssueDate { get; init; }

    [JsonPropertyName("cancellationDate")]
    public string? CancellationDate { get; init; }

    [JsonPropertyName("destroyDate")]
    public string? DestroyDate { get; init; }

    [JsonPropertyName("nonFederalFundingAmount")]
    public string? NonFederalFundingAmount { get; init; }

    [JsonPropertyName("nasaStatutoryAuthority")]
    public string? NasaStatutoryAuthority { get; init; }

}
