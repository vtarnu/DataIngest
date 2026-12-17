using System.Globalization;
using System.Net;
using System.Text.Json;

namespace ContractSummaries;

public sealed class UsaSpendingContractVerifier(HttpClient httpClient)
{
    public async Task<bool> IsContractAsync(AwardFacts facts, CancellationToken ct)
    {
        if (facts.Source != "usaspending" || string.IsNullOrWhiteSpace(facts.GeneratedId))
            return false;

        var id = facts.GeneratedId;
        if (!(id.StartsWith("CONT_AWD_", StringComparison.OrdinalIgnoreCase)
              || long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _)))
            return false;

        var uri = new Uri($"https://api.usaspending.gov/api/v2/awards/{Uri.EscapeDataString(id)}/");
        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = document.RootElement;
        if (!root.TryGetProperty("category", out var category) || category.GetString() != "contract"
            || !root.TryGetProperty("piid", out var piid)
            || !string.Equals(piid.GetString(), facts.AwardNumber, StringComparison.OrdinalIgnoreCase))
            return false;

        if (id.StartsWith("CONT_AWD_", StringComparison.OrdinalIgnoreCase))
            return root.TryGetProperty("generated_unique_award_id", out var generated)
                && string.Equals(generated.GetString(), id, StringComparison.OrdinalIgnoreCase);
        return root.TryGetProperty("id", out var internalId) && internalId.ValueKind == JsonValueKind.Number
            && internalId.TryGetInt64(out var actual)
            && long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var expected)
            && actual == expected;
    }
}
