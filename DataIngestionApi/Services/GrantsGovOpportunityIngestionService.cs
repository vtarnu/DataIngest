using System.Security.Cryptography;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public interface IGrantsGovOpportunityIngestionService
{
    Task<GrantsGovIngestionResult> IngestAsync(bool includeResponsePayloads, CancellationToken cancellationToken);
}

public sealed class GrantsGovOpportunityIngestionService(
    GrantsGovOpportunitiesClient client,
    GovernmentDataRepository repository,
    ILogger<GrantsGovOpportunityIngestionService> logger) : IGrantsGovOpportunityIngestionService
{
    private const int PageSize = 100;
    private const int DetailsPerRun = 100;

    public async Task<GrantsGovIngestionResult> IngestAsync(
        bool includeResponsePayloads,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Starting Grants.gov posted-opportunity ingestion.");
        var syncStartedUtc = await repository.GetDatabaseUtcNowAsync(cancellationToken);
        var offset = 0;
        var savedCount = 0;
        var detailsFetched = 0;
        var pagesProcessed = 0;
        var searchResponses = includeResponsePayloads ? new List<GrantsGovSearchResponse>() : null;
        var detailResponses = includeResponsePayloads ? new List<GrantsGovFetchResponse>() : null;

        while (true)
        {
            var pageStopwatch = Stopwatch.StartNew();
            var searchResponse = await client.SearchAsync(offset, PageSize, cancellationToken);
            var page = searchResponse.Data
                ?? throw new InvalidOperationException("Grants.gov search response did not contain result data.");
            searchResponses?.Add(searchResponse);
            pagesProcessed++;
            var recordsBeforePage = savedCount;
            var detailsBeforePage = detailsFetched;
            logger.LogInformation(
                "Processing Grants.gov search page {PageNumber}: offset {Offset}, {RecordCount} records, {HitCount} total matches.",
                pagesProcessed,
                offset,
                page.Opportunities.Count,
                page.HitCount);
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
                    detailResponses?.Add(details);
                    detailsFetched++;
                }

                savedCount++;
            }

            logger.LogInformation(
                "Persisted Grants.gov page {PageNumber} in {ElapsedMilliseconds} ms: {RecordCount} search records and {DetailsFetchedCount} full details.",
                pagesProcessed,
                pageStopwatch.ElapsedMilliseconds,
                savedCount - recordsBeforePage,
                detailsFetched - detailsBeforePage);
            offset += page.Opportunities.Count;
            if (page.Opportunities.Count == 0 || offset >= page.HitCount)
            {
                break;
            }
        }

        await repository.RecordGrantsGovSyncAsync(syncStartedUtc, cancellationToken);
        var result = new GrantsGovIngestionResult(
            savedCount,
            detailsFetched,
            DateTimeOffset.UtcNow,
            searchResponses ?? new List<GrantsGovSearchResponse>(),
            detailResponses ?? new List<GrantsGovFetchResponse>());
        logger.LogInformation(
            "Grants.gov ingestion completed in {ElapsedMilliseconds} ms: processed {RecordCount} posted opportunities across {PageCount} pages and refreshed details for {DetailsFetchedCount} opportunities.",
            stopwatch.ElapsedMilliseconds,
            result.RecordsProcessed,
            pagesProcessed,
            result.DetailsFetched);
        return result;
    }
}
