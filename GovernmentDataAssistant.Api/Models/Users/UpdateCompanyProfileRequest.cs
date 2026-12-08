using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GovernmentDataAssistant.Api.Models.Users;

public sealed class UpdateCompanyProfileRequest
{
    [Required]
    [StringLength(250, MinimumLength = 1)]
    public string CompanyName { get; init; } = string.Empty;

    [StringLength(250)]
    public string? Website { get; init; }

    public string? Description { get; init; }

    public string? Capabilities { get; init; }

    [StringLength(20)]
    public string? PrimaryNAICS { get; init; }

    [JsonRequired]
    [StringLength(12, MinimumLength = 12)]
    public string? SamUei { get; init; }
}
