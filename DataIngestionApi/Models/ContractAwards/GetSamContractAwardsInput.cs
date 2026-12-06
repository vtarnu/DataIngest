using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace DataIngestionApi.Models;

public sealed class GetSamContractAwardsInput : IValidatableObject
{
    [Range(1, 100)]
    public int Limit { get; init; } = 10;

    [Range(1, int.MaxValue)]
    public int Offset { get; init; } = 1;

    [SamContractAwardsQuery("q")]
    public string? Query { get; init; }

    [SamContractAwardsQuery("piid")]
    public string? Piid { get; init; }

    [SamContractAwardsQuery("awardOrIDV")]
    public string? AwardOrIdv { get; init; }

    [SamContractAwardsQuery("awardOrIDVTypeCode")]
    public string? AwardOrIdvTypeCode { get; init; }

    [SamContractAwardsQuery("naicsCode")]
    public string? NaicsCode { get; init; }

    [SamContractAwardsQuery("awardeeCageCode")]
    public string? AwardeeCageCode { get; init; }

    [SamContractAwardsQuery("awardeeUniqueEntityId")]
    public string? AwardeeUniqueEntityId { get; init; }

    [SamContractAwardsQuery("awardeeLegalBusinessName")]
    public string? AwardeeLegalBusinessName { get; init; }

    [SamContractAwardsQuery("contractingDepartmentName")]
    public string? ContractingDepartmentName { get; init; }

    [SamContractAwardsQuery("contractingSubtierName")]
    public string? ContractingSubtierName { get; init; }

    [SamContractAwardsQuery("contractingOfficeCode")]
    public string? ContractingOfficeCode { get; init; }

    [SamContractAwardsQuery("dateSigned")]
    public string? DateSigned { get; init; }

    [SamContractAwardsQuery("dateSignedFrom")]
    public string? DateSignedFrom { get; init; }

    [SamContractAwardsQuery("dateSignedTo")]
    public string? DateSignedTo { get; init; }

    [SamContractAwardsQuery("fiscalYear")]
    public string? FiscalYear { get; init; }

    [SamContractAwardsQuery("includeSections")]
    public string? IncludeSections { get; init; }

    [SamContractAwardsQuery("dollarsObligated")]
    public string? DollarsObligated { get; init; }

    [SamContractAwardsQuery("totalDollarsObligated")]
    public string? TotalDollarsObligated { get; init; }

    [SamContractAwardsQuery("approvedDate")]
    public string? ApprovedDate { get; init; }

    [SamContractAwardsQuery("closedDate")]
    public string? ClosedDate { get; init; }

    [SamContractAwardsQuery("closedStatus")]
    public string? ClosedStatus { get; init; }

    [SamContractAwardsQuery("solicitationID")]
    public string? SolicitationId { get; init; }

    [SamContractAwardsQuery("solicitationDate")]
    public string? SolicitationDate { get; init; }

    [SamContractAwardsQuery("documentVersion")]
    public string? DocumentVersion { get; init; }

    [SamContractAwardsQuery("awardOrIDVTypeName")]
    public string? AwardOrIdvTypeName { get; init; }

    [SamContractAwardsQuery("contractingSubtierCode")]
    public string? ContractingSubtierCode { get; init; }

    [SamContractAwardsQuery("contractingDepartmentCode")]
    public string? ContractingDepartmentCode { get; init; }

    [SamContractAwardsQuery("coBusSizeDeterminationCode")]
    public string? CoBusSizeDeterminationCode { get; init; }

    [SamContractAwardsQuery("coBusSizeDeterminationName")]
    public string? CoBusSizeDeterminationName { get; init; }

    [SamContractAwardsQuery("createdDate")]
    public string? CreatedDate { get; init; }

    [SamContractAwardsQuery("currentCompletionDate")]
    public string? CurrentCompletionDate { get; init; }

    [SamContractAwardsQuery("awardeeZipCode")]
    public string? AwardeeZipCode { get; init; }

    [SamContractAwardsQuery("awardeeCityName")]
    public string? AwardeeCityName { get; init; }

    [SamContractAwardsQuery("awardeeCongressionalDistrict")]
    public string? AwardeeCongressionalDistrict { get; init; }

    [SamContractAwardsQuery("awardeeCountryCode")]
    public string? AwardeeCountryCode { get; init; }

    [SamContractAwardsQuery("awardeeCountryName")]
    public string? AwardeeCountryName { get; init; }

    [SamContractAwardsQuery("awardeeDoingBusinessAsName")]
    public string? AwardeeDoingBusinessAsName { get; init; }

    [SamContractAwardsQuery("awardeeStateCode")]
    public string? AwardeeStateCode { get; init; }

    [SamContractAwardsQuery("awardeeStateName")]
    public string? AwardeeStateName { get; init; }

    [SamContractAwardsQuery("fundingSubtierCode")]
    public string? FundingSubtierCode { get; init; }

    [SamContractAwardsQuery("fundingSubtierName")]
    public string? FundingSubtierName { get; init; }

    [SamContractAwardsQuery("fundingDepartmentCode")]
    public string? FundingDepartmentCode { get; init; }

    [SamContractAwardsQuery("fundingDepartmentName")]
    public string? FundingDepartmentName { get; init; }

    [SamContractAwardsQuery("lastModifiedDate")]
    public string? LastModifiedDate { get; init; }

    [SamContractAwardsQuery("clingerCohenActCode")]
    public string? ClingerCohenActCode { get; init; }

    [SamContractAwardsQuery("clingerCohenActName")]
    public string? ClingerCohenActName { get; init; }

    [SamContractAwardsQuery("materialsSuppliesArticlesAndEquipCode")]
    public string? MaterialsSuppliesArticlesAndEquipCode { get; init; }

    [SamContractAwardsQuery("materialsSuppliesArticlesAndEquipName")]
    public string? MaterialsSuppliesArticlesAndEquipName { get; init; }

    [SamContractAwardsQuery("laborStandardsCode")]
    public string? LaborStandardsCode { get; init; }

    [SamContractAwardsQuery("laborStandardsName")]
    public string? LaborStandardsName { get; init; }

    [SamContractAwardsQuery("constructionWageRateRequirementsCode")]
    public string? ConstructionWageRateRequirementsCode { get; init; }

    [SamContractAwardsQuery("constructionWageRateRequirementsName")]
    public string? ConstructionWageRateRequirementsName { get; init; }

    [SamContractAwardsQuery("localAreaSetAsideName")]
    public string? LocalAreaSetAsideName { get; init; }

    [SamContractAwardsQuery("modificationNumber")]
    public string? ModificationNumber { get; init; }

    [SamContractAwardsQuery("extentCompetedCode")]
    public string? ExtentCompetedCode { get; init; }

    [SamContractAwardsQuery("extentCompetedName")]
    public string? ExtentCompetedName { get; init; }

    [SamContractAwardsQuery("typeOfSetAsideCode")]
    public string? TypeOfSetAsideCode { get; init; }

    [SamContractAwardsQuery("typeOfSetAsideName")]
    public string? TypeOfSetAsideName { get; init; }

    [SamContractAwardsQuery("solicitationProceduresCode")]
    public string? SolicitationProceduresCode { get; init; }

    [SamContractAwardsQuery("solicitationProceduresName")]
    public string? SolicitationProceduresName { get; init; }

    [SamContractAwardsQuery("contractOpportunitiesNoticeCode")]
    public string? ContractOpportunitiesNoticeCode { get; init; }

    [SamContractAwardsQuery("contractOpportunitiesNoticeName")]
    public string? ContractOpportunitiesNoticeName { get; init; }

    [SamContractAwardsQuery("multiyearContractName")]
    public string? MultiyearContractName { get; init; }

    [SamContractAwardsQuery("numberOfOffersReceived")]
    public string? NumberOfOffersReceived { get; init; }

    [SamContractAwardsQuery("nationalInterestActionCode")]
    public string? NationalInterestActionCode { get; init; }

    [SamContractAwardsQuery("nationalInterestActionName")]
    public string? NationalInterestActionName { get; init; }

    [SamContractAwardsQuery("periodOfPerformanceStartDate")]
    public string? PeriodOfPerformanceStartDate { get; init; }

    [SamContractAwardsQuery("piidSubtierCode")]
    public string? PiidSubtierCode { get; init; }

    [SamContractAwardsQuery("piidSubtierName")]
    public string? PiidSubtierName { get; init; }

    [SamContractAwardsQuery("placeOfPerformCityName")]
    public string? PlaceOfPerformCityName { get; init; }

    [SamContractAwardsQuery("placeOfPerformCongressionalDistrict")]
    public string? PlaceOfPerformCongressionalDistrict { get; init; }

    [SamContractAwardsQuery("placeOfPerformCountryCode")]
    public string? PlaceOfPerformCountryCode { get; init; }

    [SamContractAwardsQuery("placeOfPerformCountryName")]
    public string? PlaceOfPerformCountryName { get; init; }

    [SamContractAwardsQuery("placeOfPerformStateCode")]
    public string? PlaceOfPerformStateCode { get; init; }

    [SamContractAwardsQuery("placeOfPerformStateName")]
    public string? PlaceOfPerformStateName { get; init; }

    [SamContractAwardsQuery("placeOfPerformZipCode")]
    public string? PlaceOfPerformZipCode { get; init; }

    [SamContractAwardsQuery("productOrServiceCode")]
    public string? ProductOrServiceCode { get; init; }

    [SamContractAwardsQuery("productOrServiceType")]
    public string? ProductOrServiceType { get; init; }

    [SamContractAwardsQuery("reasonForModificationCode")]
    public string? ReasonForModificationCode { get; init; }

    [SamContractAwardsQuery("reasonForModificationName")]
    public string? ReasonForModificationName { get; init; }

    [SamContractAwardsQuery("referencedIdvPIIDSubtierCode")]
    public string? ReferencedIdvPiidSubtierCode { get; init; }

    [SamContractAwardsQuery("referencedIdvPIIDSubtierName")]
    public string? ReferencedIdvPiidSubtierName { get; init; }

    [SamContractAwardsQuery("referencedIdvPiid")]
    public string? ReferencedIdvPiid { get; init; }

    [SamContractAwardsQuery("referencedIdvMultipleOrSingleCode")]
    public string? ReferencedIdvMultipleOrSingleCode { get; init; }

    [SamContractAwardsQuery("referencedIdvMultipleOrSingleName")]
    public string? ReferencedIdvMultipleOrSingleName { get; init; }

    [SamContractAwardsQuery("referencedIdvPart8OrPart13")]
    public string? ReferencedIdvPart8OrPart13 { get; init; }

    [SamContractAwardsQuery("referencedIdvTypeCode")]
    public string? ReferencedIdvTypeCode { get; init; }

    [SamContractAwardsQuery("referencedIdvTypeName")]
    public string? ReferencedIdvTypeName { get; init; }

    [SamContractAwardsQuery("transactionNumber")]
    public string? TransactionNumber { get; init; }

    [SamContractAwardsQuery("piidAggregation")]
    public string? PiidAggregation { get; init; }

    [SamContractAwardsQuery("awardeeBusinessTypeCode")]
    public string? AwardeeBusinessTypeCode { get; init; }

    [SamContractAwardsQuery("awardeeBusinessTypeName")]
    public string? AwardeeBusinessTypeName { get; init; }

    [SamContractAwardsQuery("sourceSelectionProcessCode")]
    public string? SourceSelectionProcessCode { get; init; }

    [SamContractAwardsQuery("sourceSelectionProcessName")]
    public string? SourceSelectionProcessName { get; init; }

    [SamContractAwardsQuery("format")]
    public string? Format { get; init; }

    [SamContractAwardsQuery("emailId")]
    public string? EmailId { get; init; }

    [SamContractAwardsQuery("typeOfContractPricingCode")]
    public string? TypeOfContractPricingCode { get; init; }

    [SamContractAwardsQuery("typeOfContractPricingName")]
    public string? TypeOfContractPricingName { get; init; }

    [SamContractAwardsQuery("ultimateCompletionDate")]
    public string? UltimateCompletionDate { get; init; }

    [SamContractAwardsQuery("ultimateContractValue")]
    public string? UltimateContractValue { get; init; }

    [SamContractAwardsQuery("totalUltimateContractValue")]
    public string? TotalUltimateContractValue { get; init; }

    [SamContractAwardsQuery("consortiaUEI")]
    public string? ConsortiaUei { get; init; }

    [SamContractAwardsQuery("consortiaLegalBusinessName")]
    public string? ConsortiaLegalBusinessName { get; init; }

    [SamContractAwardsQuery("nonGovernmentDollars")]
    public string? NonGovernmentDollars { get; init; }

    [SamContractAwardsQuery("totalNonGovernmentDollars")]
    public string? TotalNonGovernmentDollars { get; init; }

    [SamContractAwardsQuery("nonTraditionalGovernmentEntityParticipationCode")]
    public string? NonTraditionalGovernmentEntityParticipationCode { get; init; }

    [SamContractAwardsQuery("nonTraditionalGovernmentEntityParticipationName")]
    public string? NonTraditionalGovernmentEntityParticipationName { get; init; }

    [SamContractAwardsQuery("typeOfAgreementName")]
    public string? TypeOfAgreementName { get; init; }

    [SamContractAwardsQuery("far41102ExceptionCode")]
    public string? Far41102ExceptionCode { get; init; }

    [SamContractAwardsQuery("far41102ExceptionName")]
    public string? Far41102ExceptionName { get; init; }

    [SamContractAwardsQuery("fundingOfficeCode")]
    public string? FundingOfficeCode { get; init; }

    [SamContractAwardsQuery("ultimateParentLegalBusinessName")]
    public string? UltimateParentLegalBusinessName { get; init; }

    [SamContractAwardsQuery("ultimateParentUniqueEntityId")]
    public string? UltimateParentUniqueEntityId { get; init; }

    [SamContractAwardsQuery("createdBy")]
    public string? CreatedBy { get; init; }

    [SamContractAwardsQuery("approvedBy")]
    public string? ApprovedBy { get; init; }

    [SamContractAwardsQuery("lastModifiedBy")]
    public string? LastModifiedBy { get; init; }

    [SamContractAwardsQuery("closedBy")]
    public string? ClosedBy { get; init; }

    [SamContractAwardsQuery("deletedStatus")]
    public string? DeletedStatus { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        const string unsupportedCharacters = "&|{}^\\";
        foreach (var property in GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.PropertyType == typeof(string) && property.GetValue(this) is string value &&
                value.IndexOfAny(unsupportedCharacters.ToCharArray()) >= 0)
            {
                yield return new ValidationResult(
                    $"{property.Name} contains a character that the SAM.gov contract-awards API does not accept.",
                    [property.Name]);
            }
        }

        if (string.Equals(PiidAggregation, "yes", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(Piid))
        {
            yield return new ValidationResult("Piid is required when PiidAggregation is enabled.", [nameof(Piid), nameof(PiidAggregation)]);
        }

        if (!string.IsNullOrWhiteSpace(Format) &&
            !string.Equals(Format, "json", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(Format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult("Format must be json or csv.", [nameof(Format)]);
        }

        if (!string.IsNullOrWhiteSpace(EmailId) && string.IsNullOrWhiteSpace(Format))
        {
            yield return new ValidationResult("Format is required when EmailId is provided.", [nameof(EmailId), nameof(Format)]);
        }
    }
}
