using System.ComponentModel.DataAnnotations;

namespace DataIngestionApi.Models;

public sealed class GetSamContractOpportunitiesInput : IValidatableObject
{
    [Required]
    public DateOnly? PostedFrom { get; init; }

    [Required]
    public DateOnly? PostedTo { get; init; }

    public string? ProcurementType { get; init; }

    public string? SolicitationNumber { get; init; }

    public string? NoticeId { get; init; }

    public string? Title { get; init; }

    public string? State { get; init; }

    public string? Zip { get; init; }

    public string? OrganizationCode { get; init; }

    public string? OrganizationName { get; init; }

    public string? DepartmentName { get; init; }

    public string? SubtierName { get; init; }

    public string? Status { get; init; }

    public string? TypeOfSetAside { get; init; }

    public string? TypeOfSetAsideDescription { get; init; }

    public string? NaicsCode { get; init; }

    public string? ClassificationCode { get; init; }

    public DateOnly? ResponseDeadlineFrom { get; init; }

    public DateOnly? ResponseDeadlineTo { get; init; }

    [Range(1, 1000)]
    public int Limit { get; init; } = 100;

    [Range(0, int.MaxValue)]
    public int Offset { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PostedFrom is { } postedFrom && PostedTo is { } postedTo)
        {
            if (postedFrom > postedTo)
            {
                yield return new ValidationResult("PostedFrom must be on or before PostedTo.", [nameof(PostedFrom), nameof(PostedTo)]);
            }
            else if (postedTo > postedFrom.AddYears(1))
            {
                yield return new ValidationResult("The posted-date range cannot exceed one year.", [nameof(PostedFrom), nameof(PostedTo)]);
            }
        }

        if (ResponseDeadlineFrom.HasValue != ResponseDeadlineTo.HasValue)
        {
            yield return new ValidationResult(
                "Both response-deadline dates must be supplied together.",
                [nameof(ResponseDeadlineFrom), nameof(ResponseDeadlineTo)]);
        }
        else if (ResponseDeadlineFrom is { } deadlineFrom && ResponseDeadlineTo is { } deadlineTo)
        {
            if (deadlineFrom > deadlineTo)
            {
                yield return new ValidationResult(
                    "ResponseDeadlineFrom must be on or before ResponseDeadlineTo.",
                    [nameof(ResponseDeadlineFrom), nameof(ResponseDeadlineTo)]);
            }
            else if (deadlineTo > deadlineFrom.AddYears(1))
            {
                yield return new ValidationResult(
                    "The response-deadline range cannot exceed one year.",
                    [nameof(ResponseDeadlineFrom), nameof(ResponseDeadlineTo)]);
            }
        }
    }
}
