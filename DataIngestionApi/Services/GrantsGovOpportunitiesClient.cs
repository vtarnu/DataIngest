using System.Diagnostics;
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

    public async Task<GrantsGovSearchResponse> SearchAsync(
        int startRecord,
        int rows,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var request = new GrantsGovSearchRequest
        {
            StartRecordNum = startRecord,
            Rows = rows
        };
        logger.LogInformation(
            "Calling Grants.gov opportunity search at offset {StartRecord} with page size {Rows}.",
            startRecord,
            rows);

        try
        {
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
                "Grants.gov search completed with HTTP {StatusCode} in {ElapsedMilliseconds} ms; returned {RecordCount} records at offset {StartRecord} of {HitCount}.",
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                data.Opportunities.Count,
                data.StartRecord,
                data.HitCount);
            return result;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(
                exception,
                "Grants.gov search timed out after {ElapsedMilliseconds} ms; configured HTTP timeout is {TimeoutSeconds} seconds.",
                stopwatch.ElapsedMilliseconds,
                httpClient.Timeout.TotalSeconds);
            throw new HttpRequestException("Grants.gov opportunity search timed out.", exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(
                exception,
                "Grants.gov search failed after {ElapsedMilliseconds} ms with HTTP status {StatusCode}.",
                stopwatch.ElapsedMilliseconds,
                exception.StatusCode is { } statusCode ? (int)statusCode : null);
            throw;
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "Grants.gov search returned invalid JSON after {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public async Task<GrantsGovFetchResponse> FetchOpportunityAsync(
        long opportunityId,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Calling Grants.gov detail endpoint for opportunity {OpportunityId}.", opportunityId);
        try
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

            logger.LogInformation(
                "Grants.gov detail request completed with HTTP {StatusCode} for opportunity {OpportunityId} in {ElapsedMilliseconds} ms.",
                (int)response.StatusCode,
                opportunityId,
                stopwatch.ElapsedMilliseconds);
            return result;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(
                exception,
                "Grants.gov detail request timed out for opportunity {OpportunityId} after {ElapsedMilliseconds} ms; configured HTTP timeout is {TimeoutSeconds} seconds.",
                opportunityId,
                stopwatch.ElapsedMilliseconds,
                httpClient.Timeout.TotalSeconds);
            throw new HttpRequestException($"Grants.gov detail request timed out for opportunity {opportunityId}.", exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(
                exception,
                "Grants.gov detail request failed for opportunity {OpportunityId} after {ElapsedMilliseconds} ms with HTTP status {StatusCode}.",
                opportunityId,
                stopwatch.ElapsedMilliseconds,
                exception.StatusCode is { } statusCode ? (int)statusCode : null);
            throw;
        }
        catch (JsonException exception)
        {
            logger.LogError(
                exception,
                "Grants.gov detail response for opportunity {OpportunityId} contained invalid JSON after {ElapsedMilliseconds} ms.",
                opportunityId,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
