using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class GrantsGovOpportunitiesClient(
    HttpClient httpClient,
    ILogger<GrantsGovOpportunitiesClient> logger)
{
    private const string SearchEndpoint = "https://api.grants.gov/v1/api/search2";
    private const string FetchEndpoint = "https://api.grants.gov/v1/api/fetchOpportunity";

    public async Task<GrantsGovSearchData> SearchAsync(
        int startRecord,
        int rows,
        CancellationToken cancellationToken)
    {
        var request = new GrantsGovSearchRequest
        {
            StartRecordNum = startRecord,
            Rows = rows
        };
        using var response = await httpClient.PostAsJsonAsync(SearchEndpoint, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Grants.gov search returned HTTP {(int)response.StatusCode} ({response.StatusCode}).",
                null,
                response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<GrantsGovSearchResponse>(cancellationToken)
            ?? throw new HttpRequestException(
                "Grants.gov returned an empty opportunity search response.",
                null,
                HttpStatusCode.BadGateway);
        if (result.ErrorCode != 0)
        {
            throw new HttpRequestException($"Grants.gov search failed: {result.Message ?? "unspecified API error"}.");
        }

        var data = result.Data
            ?? throw new HttpRequestException("Grants.gov search response did not contain result data.", null, HttpStatusCode.BadGateway);
        logger.LogInformation(
            "Grants.gov search returned {RecordCount} records at offset {StartRecord} of {HitCount}.",
            data.Opportunities.Count,
            data.StartRecord,
            data.HitCount);
        return data;
    }

    public async Task<GrantsGovFetchResponse> FetchOpportunityAsync(
        long opportunityId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            FetchEndpoint,
            new GrantsGovFetchRequest { OpportunityId = opportunityId },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Grants.gov detail request returned HTTP {(int)response.StatusCode} ({response.StatusCode}) for opportunity {opportunityId}.",
                null,
                response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<GrantsGovFetchResponse>(cancellationToken)
            ?? throw new HttpRequestException(
                $"Grants.gov returned an empty detail response for opportunity {opportunityId}.",
                null,
                HttpStatusCode.BadGateway);
        if (result.ErrorCode != 0 || result.Data.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw new HttpRequestException(
                $"Grants.gov could not return opportunity {opportunityId}: {result.Message ?? "unspecified API error"}.");
        }

        return result;
    }
}
