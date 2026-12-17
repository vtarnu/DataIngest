using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ContractSummaries;

public sealed record AwardFacts(
    string Source, Guid Id, string AwardNumber, string? RecordKey, string? GeneratedId, string? Description,
    string? Agency, string? Vendor,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? Amount,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal? PotentialAmount,
    DateOnly? SignedDate, DateOnly? StartDate, DateOnly? EndDate, string? Naics, string? Psc,
    string? Competition, string? SetAside, string? ProductOrService);

public sealed record SummaryState(
    string Status, string? Summary, DateTimeOffset? GeneratedUtc, string? ModelVersion);

public sealed record SummaryClaim(string Source, Guid AwardId, Guid LeaseId, byte[] SourceHash);

public static class ContractSummaryVersion
{
    public const string Prompt = "contract-summary-v1";

    public static string Model(IConfiguration configuration)
    {
        var value = configuration["ContractSummaries:ModelVersion"] ?? configuration["AzureOpenAI:DeploymentName"];
        if (string.IsNullOrWhiteSpace(value) || value.Length > 200)
            throw new InvalidOperationException("Configure ContractSummaries:ModelVersion or AzureOpenAI:DeploymentName with a nonempty value of at most 200 characters.");
        return value;
    }

    public static byte[] Hash(AwardFacts facts) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(facts)));
}
