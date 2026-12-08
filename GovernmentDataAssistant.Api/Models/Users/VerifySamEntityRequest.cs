using System.ComponentModel.DataAnnotations;

namespace GovernmentDataAssistant.Api.Models.Users;

public sealed class VerifySamEntityRequest
{
    [Required]
    [StringLength(12, MinimumLength = 12)]
    public string Uei { get; init; } = string.Empty;
}
