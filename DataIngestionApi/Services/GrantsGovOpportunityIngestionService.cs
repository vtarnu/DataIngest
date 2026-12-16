using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public interface IGrantsGovOpportunityIngestionService
{
    Task<GrantsGovIngestionResult> IngestAsync(CancellationToken cancellationToken);
}

public sealed class GrantsGovOpportunityIngestionService(
    GrantsGovOpportunitiesClient client,
    GovernmentDataRepository repository,
    ILogger<GrantsGovOpportunityIngestionService> logger) : IGrantsGovOpportunityIngestionService
{
    private const int PageSize = 100;
    private const int DetailsPerRun = 100;

    public async Task<GrantsGovIngestionResult> IngestAsync(CancellationToken cancellationToken)
    {
        var syncStartedUtc = await repository.GetDatabaseUtcNowAsync(cancellationToken);
        var offset = 0;
        var savedCount = 0;
        var detailsFetched = 0;

        while (true)
        {
            var page = await client.SearchAsync(offset, PageSize, cancellationToken);
            foreach (var hit in page.Opportunities)
            {
                if (hit.Id <= 0)
                {
                    throw new InvalidOperationException("Grants.gov returned an opportunity without a valid id.");
                }

                var searchJson = JsonSerializer.Serialize(hit);
                var canonicalSearchJson = JsonSerializer.Serialize(new
                {
                    hit.Id,
                    hit.Number,
                    hit.Title,
                    hit.AgencyCode,
                    hit.AgencyName,
                    hit.OpenDate,
                    hit.CloseDate,
                    hit.OpportunityStatus,
                    hit.DocumentType,
                    AssistanceListings = hit.AssistanceListings?.OrderBy(value => value, StringComparer.Ordinal).ToArray()
                });
                var searchHash = Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(canonicalSearchJson)));
                var shouldFetchDetails = await repository.SaveGrantOpportunityHitAsync(
                    hit,
                    searchJson,
                    searchHash,
                    cancellationToken);

                if (shouldFetchDetails && detailsFetched < DetailsPerRun)
                {
                    var details = await client.FetchOpportunityAsync(hit.Id, cancellationToken);
                    await repository.SaveGrantOpportunityDetailsAsync(
                        hit,
                        details.Data,
                        searchHash,
                        cancellationToken);
                    detailsFetched++;
                }

                savedCount++;
            }

            offset += page.Opportunities.Count;
            if (page.Opportunities.Count == 0 || offset >= page.HitCount)
            {
                break;
            }
        }

        await repository.RecordGrantsGovSyncAsync(syncStartedUtc, cancellationToken);
        var result = new GrantsGovIngestionResult(savedCount, detailsFetched, DateTimeOffset.UtcNow);
        logger.LogInformation(
            "Grants.gov ingestion processed {RecordCount} posted opportunities and refreshed details for {DetailsFetchedCount} opportunities.",
            result.RecordsProcessed,
            result.DetailsFetched);
        return result;
    }
}
