using System.Text.Json;
using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Models;

namespace GovernmentDataAssistant.Api.Services;

public interface IOpportunitySearchService
{
    Task<IReadOnlyList<OpportunitySearchResponse>> SearchAsync(
        Guid? companyId, Guid companyProfileId, string? query, CancellationToken cancellationToken);
}

public sealed class OpportunitySearchService(AssistantDataRepository repository) : IOpportunitySearchService
{
    public async Task<IReadOnlyList<OpportunitySearchResponse>> SearchAsync(
        Guid? companyId, Guid companyProfileId, string? query, CancellationToken cancellationToken)
    {
        var json = await repository.SearchOpportunitiesAsync(
            companyId, companyProfileId, query, null, null, 20, cancellationToken);
        return JsonSerializer.Deserialize<List<OpportunitySearchResponse>>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("The opportunity search returned an invalid response.");
    }
}
