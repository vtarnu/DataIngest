using System.Text.Json.Serialization;

namespace GovernmentDataAiWorker.Models.CompanyProfiles;

public sealed class AiCompanyProfileResult
{
    [JsonPropertyName("executiveSummary")]
    public string ExecutiveSummary { get; init; } = string.Empty;

    [JsonPropertyName("coreCapabilities")]
    public List<string> CoreCapabilities { get; init; } = [];

    [JsonPropertyName("industryKeywords")]
    public List<string> IndustryKeywords { get; init; } = [];

    [JsonPropertyName("preferredAgencies")]
    public List<string> PreferredAgencies { get; init; } = [];

    [JsonPropertyName("preferredNaics")]
    public List<string> PreferredNaics { get; init; } = [];
}
