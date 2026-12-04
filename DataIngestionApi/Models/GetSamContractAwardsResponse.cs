using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class GetSamContractAwardsResponse
{
    [JsonPropertyName("totalRecords")]
    public string? TotalRecords { get; init; }

    [JsonPropertyName("limit")]
    public string? Limit { get; init; }

    [JsonPropertyName("offset")]
    public string? Offset { get; init; }

    [JsonPropertyName("piidAggregation")]
    public SamContractAwardsPiidAggregation? PiidAggregation { get; init; }

    [JsonPropertyName("awardSummary")]
    public IReadOnlyList<SamContractAwardSummary> AwardSummary { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

public sealed class SamContractAwardsPiidAggregation
{
    [JsonPropertyName("awardFamilySummary")]
    public SamContractAwardsAwardFamilySummary? AwardFamilySummary { get; init; }

    [JsonPropertyName("referencingDosOrBpaCallsSummary")]
    public SamContractAwardsReferencingDosOrBpaCallsSummary? ReferencingDosOrBpaCallsSummary { get; init; }

    [JsonPropertyName("bpaSummary")]
    public SamContractAwardsBpaSummary? BpaSummary { get; init; }

    [JsonPropertyName("bpaCallSummary")]
    public SamContractAwardsBpaCallSummary? BpaCallSummary { get; init; }
}

public sealed class SamContractAwardsAwardFamilySummary
{
    [JsonPropertyName("count")]
    public string? Count { get; init; }

    [JsonPropertyName("totalDollars")]
    public string? TotalDollars { get; init; }
}

public sealed class SamContractAwardsReferencingDosOrBpaCallsSummary
{
    [JsonPropertyName("baseCount")]
    public string? BaseCount { get; init; }

    [JsonPropertyName("totalCount")]
    public string? TotalCount { get; init; }

    [JsonPropertyName("totalDollars")]
    public string? TotalDollars { get; init; }
}

public sealed class SamContractAwardsBpaSummary
{
    [JsonPropertyName("baseCount")]
    public string? BaseCount { get; init; }

    [JsonPropertyName("totalCount")]
    public string? TotalCount { get; init; }

    [JsonPropertyName("totalDollars")]
    public string? TotalDollars { get; init; }
}

public sealed class SamContractAwardsBpaCallSummary
{
    [JsonPropertyName("baseCount")]
    public string? BaseCount { get; init; }

    [JsonPropertyName("totalCount")]
    public string? TotalCount { get; init; }

    [JsonPropertyName("totalDollars")]
    public string? TotalDollars { get; init; }
}

public sealed class SamContractAwardSummary
{
    [JsonPropertyName("contractId")]
    public SamContractAwardId? ContractId { get; init; }

    [JsonPropertyName("oldContractId")]
    public SamContractAwardOldContractId? OldContractId { get; init; }

    [JsonPropertyName("coreData")]
    public SamContractAwardCoreData? CoreData { get; init; }

    [JsonPropertyName("awardDetails")]
    public SamContractAwardDetails? AwardDetails { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

public sealed class SamContractAwardId
{
    [JsonPropertyName("subtier")]
    public SamContractAwardsCodeName? Subtier { get; init; }

    [JsonPropertyName("piid")]
    public string? Piid { get; init; }

    [JsonPropertyName("modificationNumber")]
    public string? ModificationNumber { get; init; }

    [JsonPropertyName("transactionNumber")]
    public string? TransactionNumber { get; init; }

    [JsonPropertyName("referencedIDVSubtier")]
    public SamContractAwardsCodeName? ReferencedIdvSubtier { get; init; }

    [JsonPropertyName("referencedIDVPiid")]
    public string? ReferencedIdvPiid { get; init; }

    [JsonPropertyName("referencedIDVModificationNumber")]
    public string? ReferencedIdvModificationNumber { get; init; }

    [JsonPropertyName("reasonForModification")]
    public SamContractAwardsCodeName? ReasonForModification { get; init; }
}

public sealed class SamContractAwardOldContractId
{
    [JsonPropertyName("subtier")]
    public SamContractAwardsCodeName? Subtier { get; init; }

    [JsonPropertyName("piid")]
    public string? Piid { get; init; }

    [JsonPropertyName("modificationNumber")]
    public string? ModificationNumber { get; init; }

    [JsonPropertyName("transactionNumber")]
    public string? TransactionNumber { get; init; }

    [JsonPropertyName("referencedIDVSubtier")]
    public SamContractAwardsCodeName? ReferencedIdvSubtier { get; init; }

    [JsonPropertyName("referencedIDVPiid")]
    public string? ReferencedIdvPiid { get; init; }

    [JsonPropertyName("referencedIDVModificationNumber")]
    public string? ReferencedIdvModificationNumber { get; init; }
}

public sealed class SamContractAwardCoreData
{
    [JsonPropertyName("coreVersionId")]
    public string? CoreVersionId { get; init; }

    [JsonPropertyName("solicitationId")]
    public string? SolicitationId { get; init; }

    [JsonPropertyName("solicitationDate")]
    public string? SolicitationDate { get; init; }

    [JsonPropertyName("awardOrIDV")]
    public string? AwardOrIdv { get; init; }

    [JsonPropertyName("awardOrIDVType")]
    public SamContractAwardsCodeName? AwardOrIdvType { get; init; }

    [JsonPropertyName("initiative")]
    public SamContractAwardsCodeName? Initiative { get; init; }

    [JsonPropertyName("federalOrganization")]
    public SamContractAwardFederalOrganization? FederalOrganization { get; init; }

    [JsonPropertyName("acquisitionData")]
    public SamContractAwardAcquisitionData? AcquisitionData { get; init; }

    [JsonPropertyName("legislativeMandates")]
    public SamContractAwardLegislativeMandates? LegislativeMandates { get; init; }

    [JsonPropertyName("principalPlaceOfPerformance")]
    public SamContractAwardPlaceOfPerformance? PrincipalPlaceOfPerformance { get; init; }

    [JsonPropertyName("productOrServiceInformation")]
    public SamContractAwardProductOrServiceInformation? ProductOrServiceInformation { get; init; }

    [JsonPropertyName("competitionInformation")]
    public SamContractAwardCompetitionInformation? CompetitionInformation { get; init; }

    [JsonPropertyName("acquisitionMarketingData")]
    public SamContractAwardAcquisitionMarketingData? AcquisitionMarketingData { get; init; }

    [JsonPropertyName("preferenceProgramsInformation")]
    public SamContractAwardPreferenceProgramsInformation? PreferenceProgramsInformation { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

public sealed class SamContractAwardFederalOrganization
{
    [JsonPropertyName("contractingInformation")]
    public SamContractAwardOrganizationInformation? ContractingInformation { get; init; }

    [JsonPropertyName("fundingInformation")]
    public SamContractAwardFundingInformation? FundingInformation { get; init; }
}

public sealed class SamContractAwardOrganizationInformation
{
    [JsonPropertyName("contractingDepartment")]
    public SamContractAwardsCodeName? ContractingDepartment { get; init; }

    [JsonPropertyName("contractingSubtier")]
    public SamContractAwardsCodeName? ContractingSubtier { get; init; }

    [JsonPropertyName("contractingOffice")]
    public SamContractAwardOffice? ContractingOffice { get; init; }
}

public sealed class SamContractAwardOffice
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    }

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

public sealed class SamContractAwardLegislativeMandates
{
    [JsonPropertyName("clingerCohenAct")]
    public SamContractAwardsCodeName? ClingerCohenAct { get; init; }

    [JsonPropertyName("materialsSuppliesArticlesEquipment")]
    public SamContractAwardsCodeName? MaterialsSuppliesArticlesEquipment { get; init; }

    [JsonPropertyName("laborStandards")]
    public SamContractAwardsCodeName? LaborStandards { get; init; }

    [JsonPropertyName("constructionWageRateRequirements")]
    public SamContractAwardsCodeName? ConstructionWageRateRequirements { get; init; }

    [JsonPropertyName("interagencyContractingAuthority")]
    public SamContractAwardsCodeName? InteragencyContractingAuthority { get; init; }

    [JsonPropertyName("otherStatutoryAuthority")]
    public string? OtherStatutoryAuthority { get; init; }

    [JsonPropertyName("additionalReporting")]
    public SamContractAwardsCodeName? AdditionalReporting { get; init; }
}

public sealed class SamContractAwardPlaceOfPerformance
{
    [JsonPropertyName("city")]
    public SamContractAwardsCodeName? City { get; init; }

    [JsonPropertyName("county")]
    public SamContractAwardsCodeName? County { get; init; }

    [JsonPropertyName("state")]
    public SamContractAwardsCodeName? State { get; init; }

    [JsonPropertyName("zipCode")]
    public string? ZipCode { get; init; }

    [JsonPropertyName("congressionalDistrict")]
    public string? CongressionalDistrict { get; init; }

    [JsonPropertyName("country")]
    public SamContractAwardsCodeName? Country { get; init; }
}

public sealed class SamContractAwardProductOrServiceInformation
{
    [JsonPropertyName("recoveredMaterialClauses")]
    public SamContractAwardsCodeName? RecoveredMaterialClauses { get; init; }

    [JsonPropertyName("productOrService")]
    public SamContractAwardProductOrService? ProductOrService { get; init; }

    [JsonPropertyName("principalNaics")]
    public IReadOnlyList<SamContractAwardsCodeName>? PrincipalNaics { get; init; }

    [JsonPropertyName("contractBundling")]
    public SamContractAwardsCodeName? ContractBundling { get; init; }

    [JsonPropertyName("dodAcquisitionProgram")]
    public SamContractAwardsCodeName? DodAcquisitionProgram { get; init; }

    [JsonPropertyName("dodClaimantProgram")]
    public SamContractAwardsCodeName? DodClaimantProgram { get; init; }

    [JsonPropertyName("gfeGfp")]
    public SamContractAwardsCodeName? GfeGfp { get; init; }

    [JsonPropertyName("informationTechnologyCommercialItemCategory")]
    public SamContractAwardsCodeName? InformationTechnologyCommercialItemCategory { get; init; }

    [JsonPropertyName("countryOfOrigin")]
    public SamContractAwardsCodeName? CountryOfOrigin { get; init; }

    [JsonPropertyName("naicsSource")]
    public SamContractAwardsCodeName? NaicsSource { get; init; }

    [JsonPropertyName("idvNAICS")]
    public SamContractAwardsCodeName? IdvNaics { get; init; }

    [JsonPropertyName("descriptionOfContractRequirement")]
    public string? DescriptionOfContractRequirement { get; init; }

    [JsonPropertyName("useOfEpaDesignatedProducts")]
    public SamContractAwardsCodeName? UseOfEpaDesignatedProducts { get; init; }

    [JsonPropertyName("placeOfManufacture")]
    public SamContractAwardsCodeName? PlaceOfManufacture { get; init; }

    [JsonPropertyName("domesticOrForeignEntity")]
    public SamContractAwardsCodeName? DomesticOrForeignEntity { get; init; }

    [JsonPropertyName("seaTransportation")]
    public SamContractAwardSeaTransportation? SeaTransportation { get; init; }
}

public sealed class SamContractAwardProductOrService
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}

public sealed class SamContractAwardSeaTransportation
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}

public sealed class SamContractAwardCompetitionInformation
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

    [JsonPropertyName("nontraditionalGovernmentEntityParticipation")]
    public SamContractAwardsCodeName? NontraditionalGovernmentEntityParticipation { get; init; }

    [JsonPropertyName("alternativeAdvertising")]
    public SamContractAwardsCodeName? AlternativeAdvertising { get; init; }

    [JsonPropertyName("synopsisWaiverException")]
    public SamContractAwardsCodeName? SynopsisWaiverException { get; init; }
}

public sealed class SamContractAwardAcquisitionMarketingData
{
    [JsonPropertyName("whoCanUse")]
    public SamContractAwardsCodeName? WhoCanUse { get; init; }

    [JsonPropertyName("emailAddress")]
    public string? EmailAddress { get; init; }
}

public sealed class SamContractAwardPreferenceProgramsInformation
{
    [JsonPropertyName("priceEvaluationPercentDifference")]
    public string? PriceEvaluationPercentDifference { get; init; }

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

public sealed class SamContractAwardDetails
{
    [JsonPropertyName("dates")]
    public SamContractAwardDates? Dates { get; init; }

    [JsonPropertyName("dollars")]
    public SamContractAwardDollars? Dollars { get; init; }

    [JsonPropertyName("totalContractDollars")]
    public SamContractAwardTotalDollars? TotalContractDollars { get; init; }

    [JsonPropertyName("treasuryAccount")]
    public SamContractAwardTreasuryAccount? TreasuryAccount { get; init; }

    [JsonPropertyName("contractData")]
    public SamContractAwardContractData? ContractData { get; init; }

    [JsonPropertyName("productOrServiceInformation")]
    public SamContractAwardDetailedProductOrServiceInformation? ProductOrServiceInformation { get; init; }

    [JsonPropertyName("competitionInformation")]
    public SamContractAwardDetailedCompetitionInformation? CompetitionInformation { get; init; }

    [JsonPropertyName("preferenceProgramsInformation")]
    public SamContractAwardDetailedPreferenceProgramsInformation? PreferenceProgramsInformation { get; init; }

    [JsonPropertyName("legislativeMandates")]
    public SamContractAwardDetailedLegislativeMandates? LegislativeMandates { get; init; }

    [JsonPropertyName("contractMarketingData")]
    public SamContractAwardContractMarketingData? ContractMarketingData { get; init; }

    [JsonPropertyName("awardeeData")]
    public SamContractAwardeeData? AwardeeData { get; init; }

    [JsonPropertyName("nasaSpecificData")]
    public SamContractAwardNasaSpecificData? NasaSpecificData { get; init; }

    [JsonPropertyName("transactionData")]
    public SamContractAwardTransactionData? TransactionData { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

public sealed class SamContractAwardDates
{
    [JsonPropertyName("dateSigned")]
    public string? DateSigned { get; init; }

    [JsonPropertyName("periodOfPerformanceStartDate")]
    public string? PeriodOfPerformanceStartDate { get; init; }

    [JsonPropertyName("currentCompletionDate")]
    public string? CurrentCompletionDate { get; init; }

    [JsonPropertyName("ultimateCompletionDate")]
    public string? UltimateCompletionDate { get; init; }

    [JsonPropertyName("lastDateToOrder")]
    public string? LastDateToOrder { get; init; }

    [JsonPropertyName("fiscalYear")]
    public string? FiscalYear { get; init; }
}

public sealed class SamContractAwardDollars
{
    [JsonPropertyName("actionObligation")]
    public string? ActionObligation { get; init; }

    [JsonPropertyName("baseDollarsObligated")]
    public string? BaseDollarsObligated { get; init; }

    [JsonPropertyName("baseAndExercisedOptionsValue")]
    public string? BaseAndExercisedOptionsValue { get; init; }

    [JsonPropertyName("baseAndAllOptionsValue")]
    public string? BaseAndAllOptionsValue { get; init; }

    [JsonPropertyName("feePaidForUseOfService")]
    public string? FeePaidForUseOfService { get; init; }

    [JsonPropertyName("totalEstimatedOrderValue")]
    public string? TotalEstimatedOrderValue { get; init; }

    [JsonPropertyName("nonGovernmentDollars")]
    public string? NonGovernmentDollars { get; init; }
}

public sealed class SamContractAwardTotalDollars
{
    [JsonPropertyName("totalActionObligation")]
    public string? TotalActionObligation { get; init; }

    [JsonPropertyName("totalBaseAndExercisedOptionsValue")]
    public string? TotalBaseAndExercisedOptionsValue { get; init; }

    [JsonPropertyName("totalBaseAndAllOptionsValue")]
    public string? TotalBaseAndAllOptionsValue { get; init; }

    [JsonPropertyName("totalNonGovernmentDollars")]
    public string? TotalNonGovernmentDollars { get; init; }
}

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

public sealed class SamContractAwardContractData
{
    [JsonPropertyName("part8OrPart13")]
    public string? Part8OrPart13 { get; init; }

    [JsonPropertyName("costOrPricingData")]
    public SamContractAwardsCodeName? CostOrPricingData { get; init; }

    [JsonPropertyName("purchaseCardAsPaymentMethod")]
    public SamContractAwardsCodeName? PurchaseCardAsPaymentMethod { get; init; }

    [JsonPropertyName("undefinitizedAction")]
    public SamContractAwardsCodeName? UndefinitizedAction { get; init; }

    [JsonPropertyName("costAccountingStandardsClause")]
    public SamContractAwardsCodeName? CostAccountingStandardsClause { get; init; }

    [JsonPropertyName("natureOfServices")]
    public SamContractAwardsCodeName? NatureOfServices { get; init; }

    [JsonPropertyName("emergencyAcquisition")]
    public SamContractAwardsCodeName? EmergencyAcquisition { get; init; }

    [JsonPropertyName("numberOfActions")]
    public string? NumberOfActions { get; init; }

    [JsonPropertyName("referencedIDVPart8OrPart13")]
    public string? ReferencedIdvPart8OrPart13 { get; init; }

    [JsonPropertyName("referencedIDVType")]
    public SamContractAwardsCodeName? ReferencedIdvType { get; init; }

    [JsonPropertyName("referencedIDVMultipleOrSingle")]
    public SamContractAwardsCodeName? ReferencedIdvMultipleOrSingle { get; init; }
}

public sealed class SamContractAwardDetailedProductOrServiceInformation
{
    [JsonPropertyName("recoveredMaterialClauses")]
    public SamContractAwardsCodeName? RecoveredMaterialClauses { get; init; }

    [JsonPropertyName("productOrService")]
    public SamContractAwardProductOrService? ProductOrService { get; init; }

    [JsonPropertyName("principalNaics")]
    public IReadOnlyList<SamContractAwardsCodeName>? PrincipalNaics { get; init; }

    [JsonPropertyName("contractBundling")]
    public SamContractAwardsCodeName? ContractBundling { get; init; }

    [JsonPropertyName("dodAcquisitionProgram")]
    public SamContractAwardsCodeName? DodAcquisitionProgram { get; init; }

    [JsonPropertyName("dodClaimantProgram")]
    public SamContractAwardsCodeName? DodClaimantProgram { get; init; }

    [JsonPropertyName("gfeGfp")]
    public SamContractAwardsCodeName? GfeGfp { get; init; }

    [JsonPropertyName("informationTechnologyCommercialItemCategory")]
    public SamContractAwardsCodeName? InformationTechnologyCommercialItemCategory { get; init; }

    [JsonPropertyName("countryOfOrigin")]
    public SamContractAwardsCodeName? CountryOfOrigin { get; init; }

    [JsonPropertyName("naicsSource")]
    public SamContractAwardsCodeName? NaicsSource { get; init; }

    [JsonPropertyName("idvNAICS")]
    public SamContractAwardsCodeName? IdvNaics { get; init; }

    [JsonPropertyName("descriptionOfContractRequirement")]
    public string? DescriptionOfContractRequirement { get; init; }

    [JsonPropertyName("useOfEpaDesignatedProducts")]
    public SamContractAwardsCodeName? UseOfEpaDesignatedProducts { get; init; }

    [JsonPropertyName("placeOfManufacture")]
    public SamContractAwardsCodeName? PlaceOfManufacture { get; init; }

    [JsonPropertyName("domesticOrForeignEntity")]
    public SamContractAwardsCodeName? DomesticOrForeignEntity { get; init; }

    [JsonPropertyName("seaTransportation")]
    public SamContractAwardSeaTransportation? SeaTransportation { get; init; }
}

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

public sealed class SamContractAwardDetailedLegislativeMandates
{
    [JsonPropertyName("clingerCohenAct")]
    public SamContractAwardsCodeName? ClingerCohenAct { get; init; }

    [JsonPropertyName("materialsSuppliesArticlesEquipment")]
    public SamContractAwardsCodeName? MaterialsSuppliesArticlesEquipment { get; init; }

    [JsonPropertyName("laborStandards")]
    public SamContractAwardsCodeName? LaborStandards { get; init; }

    [JsonPropertyName("constructionWageRateRequirements")]
    public SamContractAwardsCodeName? ConstructionWageRateRequirements { get; init; }

    [JsonPropertyName("interagencyContractingAuthority")]
    public SamContractAwardsCodeName? InteragencyContractingAuthority { get; init; }

    [JsonPropertyName("otherStatutoryAuthority")]
    public string? OtherStatutoryAuthority { get; init; }

    [JsonPropertyName("additionalReporting")]
    public SamContractAwardsCodeName? AdditionalReporting { get; init; }
}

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

public sealed class SamContractAwardeeData
{
    [JsonPropertyName("far41102Exception")]
    public SamContractAwardsCodeName? Far41102Exception { get; init; }

    [JsonPropertyName("awardeeHeader")]
    public SamContractAwardeeHeader? AwardeeHeader { get; init; }

    [JsonPropertyName("awardeeUEIInformation")]
    public SamContractAwardeeUeiInformation? AwardeeUeiInformation { get; init; }

    [JsonPropertyName("awardeeLocation")]
    public SamContractAwardeeLocation? AwardeeLocation { get; init; }

    [JsonPropertyName("awardeeAlternateSiteCode")]
    public string? AwardeeAlternateSiteCode { get; init; }

    [JsonPropertyName("awardeeRegistrationDetails")]
    public SamContractAwardeeRegistrationDetails? AwardeeRegistrationDetails { get; init; }

    [JsonPropertyName("awardeeBusinessTypes")]
    public SamContractAwardeeBusinessTypes? AwardeeBusinessTypes { get; init; }

    [JsonPropertyName("socioEconomicData")]
    public SamContractAwardeeSocioEconomicData? SocioEconomicData { get; init; }

    [JsonPropertyName("lineOfBusiness")]
    public SamContractAwardeeLineOfBusiness? LineOfBusiness { get; init; }

    [JsonPropertyName("relationshipWithFederalGovernment")]
    public SamContractAwardeeFederalRelationship? RelationshipWithFederalGovernment { get; init; }

    [JsonPropertyName("otherGovernmentalEntities")]
    public SamContractAwardeeOtherGovernmentalEntities? OtherGovernmentalEntities { get; init; }

    [JsonPropertyName("organizationFactors")]
    public SamContractAwardeeOrganizationFactors? OrganizationFactors { get; init; }

    [JsonPropertyName("educationalEntities")]
    public SamContractAwardeeEducationalEntities? EducationalEntities { get; init; }

    [JsonPropertyName("certifications")]
    public SamContractAwardeeCertifications? Certifications { get; init; }

    [JsonPropertyName("consortia")]
    public SamContractAwardConsortia? Consortia { get; init; }
}

public sealed class SamContractAwardeeHeader
{
    [JsonPropertyName("awardeeName")]
    public string? AwardeeName { get; init; }

    [JsonPropertyName("awardeeAlternateName")]
    public string? AwardeeAlternateName { get; init; }

    [JsonPropertyName("legalBusinessName")]
    public string? LegalBusinessName { get; init; }

    [JsonPropertyName("awardeeNameFromContract")]
    public string? AwardeeNameFromContract { get; init; }

    [JsonPropertyName("awardeeDoingBusinessAsName")]
    public string? AwardeeDoingBusinessAsName { get; init; }

    [JsonPropertyName("awardeeEnabled")]
    public string? AwardeeEnabled { get; init; }
}

public sealed class SamContractAwardeeUeiInformation
{
    [JsonPropertyName("uniqueEntityId")]
    public string? UniqueEntityId { get; init; }

    [JsonPropertyName("cageCode")]
    public string? CageCode { get; init; }

    [JsonPropertyName("awardeeImmediateParentUEI")]
    public string? AwardeeImmediateParentUei { get; init; }

    [JsonPropertyName("awardeeImmediateParentName")]
    public string? AwardeeImmediateParentName { get; init; }

    [JsonPropertyName("awardeeDomesticParentUEI")]
    public string? AwardeeDomesticParentUei { get; init; }

    [JsonPropertyName("awardeeDomesticParentName")]
    public string? AwardeeDomesticParentName { get; init; }

    [JsonPropertyName("awardeeUltimateParentUniqueEntityId")]
    public string? AwardeeUltimateParentUniqueEntityId { get; init; }

    [JsonPropertyName("awardeeUltimateParentName")]
    public string? AwardeeUltimateParentName { get; init; }
}

public sealed class SamContractAwardeeLocation
{
    [JsonPropertyName("streetAddress1")]
    public string? StreetAddress1 { get; init; }

    [JsonPropertyName("streetAddress2")]
    public string? StreetAddress2 { get; init; }

    [JsonPropertyName("streetAddress3")]
    public string? StreetAddress3 { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("state")]
    public SamContractAwardsCodeName? State { get; init; }

    [JsonPropertyName("province")]
    public string? Province { get; init; }

    [JsonPropertyName("zip")]
    public string? Zip { get; init; }

    [JsonPropertyName("country")]
    public SamContractAwardsCodeName? Country { get; init; }

    [JsonPropertyName("congressionalDistrict")]
    public string? CongressionalDistrict { get; init; }

    [JsonPropertyName("phoneNumber")]
    public string? PhoneNumber { get; init; }

    [JsonPropertyName("faxNumber")]
    public string? FaxNumber { get; init; }

    [JsonPropertyName("awardeeLocationDisabledFlag")]
    public string? AwardeeLocationDisabledFlag { get; init; }

    [JsonPropertyName("awardeeDataSource")]
    public string? AwardeeDataSource { get; init; }
}

public sealed class SamContractAwardeeRegistrationDetails
{
    [JsonPropertyName("registrationDate")]
    public string? RegistrationDate { get; init; }

    [JsonPropertyName("renewalDate")]
    public string? RenewalDate { get; init; }

    [JsonPropertyName("divisionName")]
    public string? DivisionName { get; init; }

    [JsonPropertyName("divisionNumberOrOfficeCode")]
    public string? DivisionNumberOrOfficeCode { get; init; }
}

public sealed class SamContractAwardeeBusinessTypes
{
    [JsonPropertyName("isUsFederalGovernment")]
    public SamContractAwardFederalGovernmentType? IsUsFederalGovernment { get; init; }

    [JsonPropertyName("usStateGovernment")]
    public string? UsStateGovernment { get; init; }

    [JsonPropertyName("foreignGovernment")]
    public string? ForeignGovernment { get; init; }

    [JsonPropertyName("usTribalGovernment")]
    public string? UsTribalGovernment { get; init; }

    [JsonPropertyName("communityDevelopmentCorporationOwnedConcern")]
    public string? CommunityDevelopmentCorporationOwnedConcern { get; init; }

    [JsonPropertyName("isUsLocalGovernment")]
    public SamContractAwardLocalGovernmentType? IsUsLocalGovernment { get; init; }

    [JsonPropertyName("usGovernmentEntity")]
    public string? UsGovernmentEntity { get; init; }

    [JsonPropertyName("laborSurplusAreaFirm")]
    public string? LaborSurplusAreaFirm { get; init; }

    [JsonPropertyName("businessOrOrganization")]
    public SamContractAwardBusinessOrOrganization? BusinessOrOrganization { get; init; }
}

public sealed class SamContractAwardFederalGovernmentType
{
    [JsonPropertyName("usFederalGovernment")]
    public string? UsFederalGovernment { get; init; }

    [JsonPropertyName("federalAgency")]
    public string? FederalAgency { get; init; }

    [JsonPropertyName("federallyFundedResearchAndDevelopmentCorp")]
    public string? FederallyFundedResearchAndDevelopmentCorp { get; init; }
}

public sealed class SamContractAwardLocalGovernmentType
{
    [JsonPropertyName("usLocalGovernment")]
    public string? UsLocalGovernment { get; init; }

    [JsonPropertyName("city")]
    public string? City { get; init; }

    [JsonPropertyName("county")]
    public string? County { get; init; }

    [JsonPropertyName("intermunicipal")]
    public string? Intermunicipal { get; init; }

    [JsonPropertyName("localGovernmentOwned")]
    public string? LocalGovernmentOwned { get; init; }

    [JsonPropertyName("municipality")]
    public string? Municipality { get; init; }

    [JsonPropertyName("schooldistrict")]
    public string? SchoolDistrict { get; init; }

    [JsonPropertyName("township")]
    public string? Township { get; init; }
}

public sealed class SamContractAwardBusinessOrOrganization
{
    [JsonPropertyName("corporateEntityNotTaxExempt")]
    public string? CorporateEntityNotTaxExempt { get; init; }

    [JsonPropertyName("corporateEntityTaxExempt")]
    public string? CorporateEntityTaxExempt { get; init; }

    [JsonPropertyName("partnershipOrLimitedLiabilityPartnership")]
    public string? PartnershipOrLimitedLiabilityPartnership { get; init; }

    [JsonPropertyName("soleProprietorship")]
    public string? SoleProprietorship { get; init; }

    [JsonPropertyName("smallAgriculturalCooperative")]
    public string? SmallAgriculturalCooperative { get; init; }

    [JsonPropertyName("internationalOrganization")]
    public string? InternationalOrganization { get; init; }
}

public sealed class SamContractAwardeeSocioEconomicData
{
    [JsonPropertyName("alaskanNativeCorporationOwnedFirm")]
    public string? AlaskanNativeCorporationOwnedFirm { get; init; }

    [JsonPropertyName("americanIndianOwned")]
    public string? AmericanIndianOwned { get; init; }

    [JsonPropertyName("indianTribeFederallyRecognized")]
    public string? IndianTribeFederallyRecognized { get; init; }

    [JsonPropertyName("nativeHawaiianOrganizationOwnedFirm")]
    public string? NativeHawaiianOrganizationOwnedFirm { get; init; }

    [JsonPropertyName("triballyOwnedFirm")]
    public string? TriballyOwnedFirm { get; init; }

    [JsonPropertyName("veteranOwnedBusiness")]
    public string? VeteranOwnedBusiness { get; init; }

    [JsonPropertyName("serviceDisabledVeteranOwnedBusiness")]
    public string? ServiceDisabledVeteranOwnedBusiness { get; init; }

    [JsonPropertyName("serviceDisabledVeteranOwnedBusinessJointVenture")]
    public string? ServiceDisabledVeteranOwnedBusinessJointVenture { get; init; }

    [JsonPropertyName("VerySmallBusiness")]
    public string? VerySmallBusiness { get; init; }

    [JsonPropertyName("isMinorityOwnedBusiness")]
    public SamContractAwardMinorityOwnedBusiness? IsMinorityOwnedBusiness { get; init; }

    [JsonPropertyName("womenOwnedBusiness")]
    public string? WomenOwnedBusiness { get; init; }

    [JsonPropertyName("womenOwnedSmallBusiness")]
    public string? WomenOwnedSmallBusiness { get; init; }

    [JsonPropertyName("economicallyDisadvantagedWomenOwnedSmallBusiness")]
    public string? EconomicallyDisadvantagedWomenOwnedSmallBusiness { get; init; }

    [JsonPropertyName("womenOwnedSmallBusinessJointVenture")]
    public string? WomenOwnedSmallBusinessJointVenture { get; init; }

    [JsonPropertyName("economicallyDisadvantagedWomenOwnedSmallBusinessJointVenture")]
    public string? EconomicallyDisadvantagedWomenOwnedSmallBusinessJointVenture { get; init; }

    [JsonPropertyName("emergingSmallBusiness")]
    public string? EmergingSmallBusiness { get; init; }

    [JsonPropertyName("smallBusinessJointVenture")]
    public string? SmallBusinessJointVenture { get; init; }
}

public sealed class SamContractAwardMinorityOwnedBusiness
{
    [JsonPropertyName("minorityOwnedBusiness")]
    public string? MinorityOwnedBusiness { get; init; }

    [JsonPropertyName("asianPacificAmericanOwned")]
    public string? AsianPacificAmericanOwned { get; init; }

    [JsonPropertyName("blackAmericanOwned")]
    public string? BlackAmericanOwned { get; init; }

    [JsonPropertyName("hispanicAmericanOwned")]
    public string? HispanicAmericanOwned { get; init; }

    [JsonPropertyName("nativeAmericanOwned")]
    public string? NativeAmericanOwned { get; init; }

    [JsonPropertyName("subcontinentAsianAsianIndianAmericanOwned")]
    public string? SubcontinentAsianAsianIndianAmericanOwned { get; init; }

    [JsonPropertyName("individualOrConcernOtherThanOneOfThePreceding")]
    public string? IndividualOrConcernOtherThanOneOfThePreceding { get; init; }
}

public sealed class SamContractAwardeeLineOfBusiness
{
    [JsonPropertyName("communityDevelopmentCorporation")]
    public string? CommunityDevelopmentCorporation { get; init; }

    [JsonPropertyName("domesticShelter")]
    public string? DomesticShelter { get; init; }

    [JsonPropertyName("educationalInstitution")]
    public string? EducationalInstitution { get; init; }

    [JsonPropertyName("foundation")]
    public string? Foundation { get; init; }

    [JsonPropertyName("hospital")]
    public string? Hospital { get; init; }

    [JsonPropertyName("manufacturerOfGoods")]
    public string? ManufacturerOfGoods { get; init; }

    [JsonPropertyName("veterinaryHospital")]
    public string? VeterinaryHospital { get; init; }

    [JsonPropertyName("hispanicServicingInstitution")]
    public string? HispanicServicingInstitution { get; init; }
}

public sealed class SamContractAwardeeFederalRelationship
{
    [JsonPropertyName("contracts")]
    public string? Contracts { get; init; }

    [JsonPropertyName("federalassistanceawards")]
    public string? FederalAssistanceAwards { get; init; }

    [JsonPropertyName("allawards")]
    public string? AllAwards { get; init; }
}

public sealed class SamContractAwardeeOtherGovernmentalEntities
{
    [JsonPropertyName("airportAuthority")]
    public string? AirportAuthority { get; init; }

    [JsonPropertyName("councilOfGovernments")]
    public string? CouncilOfGovernments { get; init; }

    [JsonPropertyName("housingAuthoritiesPublicTribal")]
    public string? HousingAuthoritiesPublicTribal { get; init; }

    [JsonPropertyName("interstateEntity")]
    public string? InterstateEntity { get; init; }

    [JsonPropertyName("planningCommission")]
    public string? PlanningCommission { get; init; }

    [JsonPropertyName("portAuthority")]
    public string? PortAuthority { get; init; }

    [JsonPropertyName("transitAuthority")]
    public string? TransitAuthority { get; init; }
}

public sealed class SamContractAwardeeOrganizationFactors
{
    [JsonPropertyName("subchapterSCorporation")]
    public string? SubchapterSCorporation { get; init; }

    [JsonPropertyName("limitedLiabilityCorporation")]
    public string? LimitedLiabilityCorporation { get; init; }

    [JsonPropertyName("foreignOwned")]
    public string? ForeignOwned { get; init; }

    [JsonPropertyName("theAbilityOneProgram")]
    public string? TheAbilityOneProgram { get; init; }

    [JsonPropertyName("profitStructure")]
    public SamContractAwardProfitStructure? ProfitStructure { get; init; }

    [JsonPropertyName("organizationType")]
    public string? OrganizationType { get; init; }

    [JsonPropertyName("stateOfIncorporation")]
    public SamContractAwardsCodeName? StateOfIncorporation { get; init; }

    [JsonPropertyName("countryOfIncorporation")]
    public SamContractAwardsCodeName? CountryOfIncorporation { get; init; }
}

public sealed class SamContractAwardProfitStructure
{
    [JsonPropertyName("forProfitOrganization")]
    public string? ForProfitOrganization { get; init; }

    [JsonPropertyName("nonProfitOrganization")]
    public string? NonProfitOrganization { get; init; }

    [JsonPropertyName("otherNotForProfitOrganization")]
    public string? OtherNotForProfitOrganization { get; init; }
}

public sealed class SamContractAwardeeEducationalEntities
{
    [JsonPropertyName("1862LandGrantCollege")]
    public string? LandGrantCollege1862 { get; init; }

    [JsonPropertyName("1890LandGrantCollege")]
    public string? LandGrantCollege1890 { get; init; }

    [JsonPropertyName("1994LandGrantCollege")]
    public string? LandGrantCollege1994 { get; init; }

    [JsonPropertyName("historicallyBlackCollegeOrUniversity")]
    public string? HistoricallyBlackCollegeOrUniversity { get; init; }

    [JsonPropertyName("minorityInstitution")]
    public string? MinorityInstitution { get; init; }

    [JsonPropertyName("privateUniversityOrCollege")]
    public string? PrivateUniversityOrCollege { get; init; }

    [JsonPropertyName("schoolOfForestry")]
    public string? SchoolOfForestry { get; init; }

    [JsonPropertyName("stateControlledInstitutionOfHigherLearning")]
    public string? StateControlledInstitutionOfHigherLearning { get; init; }

    [JsonPropertyName("tribalCollege")]
    public string? TribalCollege { get; init; }

    [JsonPropertyName("veterinaryCollege")]
    public string? VeterinaryCollege { get; init; }

    [JsonPropertyName("alaskanNativeServicingInstitution")]
    public string? AlaskanNativeServicingInstitution { get; init; }

    [JsonPropertyName("nativeHawaiianServicingInstitution")]
    public string? NativeHawaiianServicingInstitution { get; init; }
}

public sealed class SamContractAwardeeCertifications
{
    [JsonPropertyName("sbaCertified8aProgramParticipant")]
    public string? SbaCertified8aProgramParticipant { get; init; }

    [JsonPropertyName("sbaCertified8aJointVenture")]
    public string? SbaCertified8aJointVenture { get; init; }

    [JsonPropertyName("selfCertifiedHubZoneJointVenture")]
    public string? SelfCertifiedHubZoneJointVenture { get; init; }

    [JsonPropertyName("sbaCertifiedSmallDisadvantagedBusiness")]
    public string? SbaCertifiedSmallDisadvantagedBusiness { get; init; }

    [JsonPropertyName("sbaCertifiedHubZoneFirm")]
    public string? SbaCertifiedHubZoneFirm { get; init; }

    [JsonPropertyName("sbaCertifiedEconomicallyDisadvantagedWomenOwnedSmallBusiness")]
    public string? SbaCertifiedEconomicallyDisadvantagedWomenOwnedSmallBusiness { get; init; }

    [JsonPropertyName("selfCertifiedSmallDisadvantagedBusiness")]
    public string? SelfCertifiedSmallDisadvantagedBusiness { get; init; }

    [JsonPropertyName("dotCertifiedDisadvantagedBusinessEnterprise")]
    public string? DotCertifiedDisadvantagedBusinessEnterprise { get; init; }

    [JsonPropertyName("sbaCertifiedWomenOwnedSmallBusiness")]
    public string? SbaCertifiedWomenOwnedSmallBusiness { get; init; }
}

public sealed class SamContractAwardConsortia
{
    [JsonPropertyName("memberFlag")]
    public string? MemberFlag { get; init; }

    [JsonPropertyName("uei")]
    public string? Uei { get; init; }

    [JsonPropertyName("legalBusinessName")]
    public string? LegalBusinessName { get; init; }

    [JsonPropertyName("cageCode")]
    public string? CageCode { get; init; }

    [JsonPropertyName("streetAddress")]
    public string? StreetAddress { get; init; }

    [JsonPropertyName("streetAddress2")]
    public string? StreetAddress2 { get; init; }

    [JsonPropertyName("city")]
    public SamContractAwardsCodeName? City { get; init; }

    [JsonPropertyName("county")]
    public SamContractAwardsCodeName? County { get; init; }

    [JsonPropertyName("state")]
    public SamContractAwardsCodeName? State { get; init; }

    [JsonPropertyName("zipCode")]
    public string? ZipCode { get; init; }

    [JsonPropertyName("congressionalDistrict")]
    public string? CongressionalDistrict { get; init; }

    [JsonPropertyName("country")]
    public SamContractAwardsCodeName? Country { get; init; }
}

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

public sealed class SamContractAwardTransactionData
{
    [JsonPropertyName("status")]
    public SamContractAwardsCodeName? Status { get; init; }

    [JsonPropertyName("version")]
    public string? Version { get; init; }

    [JsonPropertyName("createdBy")]
    public string? CreatedBy { get; init; }

    [JsonPropertyName("createdDate")]
    public string? CreatedDate { get; init; }

    [JsonPropertyName("lastModifiedBy")]
    public string? LastModifiedBy { get; init; }

    [JsonPropertyName("lastModifiedDate")]
    public string? LastModifiedDate { get; init; }

    [JsonPropertyName("approvedBy")]
    public string? ApprovedBy { get; init; }

    [JsonPropertyName("approvedDate")]
    public string? ApprovedDate { get; init; }

    [JsonPropertyName("closedBy")]
    public string? ClosedBy { get; init; }

    [JsonPropertyName("closedDate")]
    public string? ClosedDate { get; init; }

    [JsonPropertyName("closedStatus")]
    public string? ClosedStatus { get; init; }
}

[JsonConverter(typeof(SamContractAwardsCodeNameConverter))]
public sealed class SamContractAwardsCodeName
{
    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }
}

public sealed class SamContractAwardsCodeNameConverter : JsonConverter<SamContractAwardsCodeName>
{
    public override SamContractAwardsCodeName? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
        {
            return new SamContractAwardsCodeName { Name = GetScalarValue(root) };
        }

        string? code = null;
        string? name = null;
        var additionalData = new Dictionary<string, JsonElement>();

        foreach (var property in root.EnumerateObject())
        {
            if (property.NameEquals("code"))
            {
                code = GetScalarValue(property.Value);
            }
            else if (property.NameEquals("name"))
            {
                name = GetScalarValue(property.Value);
            }
            else
            {
                additionalData[property.Name] = property.Value.Clone();
            }
        }

        return new SamContractAwardsCodeName
        {
            Code = code,
            Name = name,
            AdditionalData = additionalData.Count == 0 ? null : additionalData
        };
    }

    public override void Write(Utf8JsonWriter writer, SamContractAwardsCodeName value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        if (value.Code is not null)
        {
            writer.WriteString("code", value.Code);
        }

        if (value.Name is not null)
        {
            writer.WriteString("name", value.Name);
        }

        if (value.AdditionalData is not null)
        {
            foreach (var (key, element) in value.AdditionalData)
            {
                if (key is not ("code" or "name"))
                {
                    writer.WritePropertyName(key);
                    element.WriteTo(writer);
                }
            }
        }

        writer.WriteEndObject();
    }

    private static string? GetScalarValue(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => element.GetRawText(),
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        _ => element.GetRawText()
    };
}
