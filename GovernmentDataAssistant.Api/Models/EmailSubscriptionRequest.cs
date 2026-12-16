using System.ComponentModel.DataAnnotations;

namespace GovernmentDataAssistant.Api.Models;

public sealed class EmailSubscriptionRequest
{
    [Required]
    public bool Enabled { get; init; }

    public bool? IncludeGrants { get; init; }
}
