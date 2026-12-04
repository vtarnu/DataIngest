using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamOpportunityPointOfContact
{
    [JsonPropertyName("fax")]
    public string? Fax { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("phone")]
    public string? Phone { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("fullName")]
    public string? FullName { get; init; }

    [JsonPropertyName("additionalInfo")]
    public IReadOnlyList<SamOpportunityAdditionalInfo>? AdditionalInfo { get; init; }
}
