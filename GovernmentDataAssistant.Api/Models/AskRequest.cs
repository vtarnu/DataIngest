using System.ComponentModel.DataAnnotations;

namespace GovernmentDataAssistant.Api.Models;

public sealed class AskRequest
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Question { get; init; } = string.Empty;

    public Guid? CompanyProfileId { get; init; }

    public Guid? AdminCompanyId { get; init; }
}
