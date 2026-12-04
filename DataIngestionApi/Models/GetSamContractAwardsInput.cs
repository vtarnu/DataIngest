using System.ComponentModel.DataAnnotations;

namespace DataIngestionApi.Models;

public sealed class GetSamContractAwardsInput : IValidatableObject
{
    [Range(1, 100)]
    public int Limit { get; init; } = 10;

    [Range(0, int.MaxValue)]
    public int Offset { get; init; }

    public string? Query { get; init; }

    public string? Piid { get; init; }

    public string? AwardOrIdv { get; init; }

    public string? AwardOrIdvTypeCode { get; init; }

    public string? NaicsCode { get; init; }

    public string? AwardeeCageCode { get; init; }

    public string? AwardeeUniqueEntityId { get; init; }

    public string? AwardeeLegalBusinessName { get; init; }

    public string? ContractingDepartmentName { get; init; }

    public string? ContractingSubtierName { get; init; }

    public string? ContractingOfficeCode { get; init; }

    public string? DateSigned { get; init; }

    public string? FiscalYear { get; init; }

    public string? IncludeSections { get; init; }

    public bool DeletedStatus { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var values = new Dictionary<string, string?>
        {
            [nameof(Query)] = Query,
            [nameof(Piid)] = Piid,
            [nameof(AwardOrIdv)] = AwardOrIdv,
            [nameof(AwardOrIdvTypeCode)] = AwardOrIdvTypeCode,
            [nameof(NaicsCode)] = NaicsCode,
            [nameof(AwardeeCageCode)] = AwardeeCageCode,
            [nameof(AwardeeUniqueEntityId)] = AwardeeUniqueEntityId,
            [nameof(AwardeeLegalBusinessName)] = AwardeeLegalBusinessName,
            [nameof(ContractingDepartmentName)] = ContractingDepartmentName,
            [nameof(ContractingSubtierName)] = ContractingSubtierName,
            [nameof(ContractingOfficeCode)] = ContractingOfficeCode,
            [nameof(DateSigned)] = DateSigned,
            [nameof(FiscalYear)] = FiscalYear,
            [nameof(IncludeSections)] = IncludeSections
        };
        const string unsupportedCharacters = "&|{}^\\";

        foreach (var (propertyName, value) in values)
        {
            if (value is not null && value.IndexOfAny(unsupportedCharacters.ToCharArray()) >= 0)
            {
                yield return new ValidationResult(
                    $"{propertyName} contains a character that the SAM.gov contract-awards API does not accept.",
                    [propertyName]);
            }
        }
    }
}
