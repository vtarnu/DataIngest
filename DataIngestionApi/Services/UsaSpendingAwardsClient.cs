using DataIngestionApi.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Services;

public sealed class UsaSpendingAwardsClient(HttpClient httpClient, ILogger<UsaSpendingAwardsClient> logger)
{
    private const string ApiEndpoint = "https://api.usaspending.gov/api/v2/search/spending_by_award/";
    private static readonly JsonSerializerOptions RequestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<PostUsaSpendingAwardsResponse> SearchAsync(
        PostUsaSpendingAwardsRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Sending USAspending.gov awards request POST {RequestUri} for award types {AwardTypeCodes}, page {Page}, limit {Limit}",
            ApiEndpoint, string.Join(',', request.Filters.AwardTypeCodes), request.Page, request.Limit);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        httpClient.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));

        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "DataIngestionApi/1.0");

        httpClient.DefaultRequestHeaders.Add(
            "Accept",
            "application/json");

        using var response = await httpClient.PostAsJsonAsync(ApiEndpoint, request, RequestJsonOptions, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError("USAspending request failed. Status={StatusCode}. Body={Body}", response.StatusCode, errorBody);

            throw new HttpRequestException($"USAspending.gov returned {(int)response.StatusCode}: {errorBody}", null, response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<PostUsaSpendingAwardsResponse>(cancellationToken)
            ?? throw new HttpRequestException(
                "USAspending.gov returned an empty awards response.",
                null,
                HttpStatusCode.BadGateway);
        logger.LogInformation(
            "USAspending.gov awards response returned {RecordCount} records on page {Page} in {ElapsedMilliseconds} ms",
            result.Results.Count, request.Page, stopwatch.ElapsedMilliseconds);
        return result;
    }
}
