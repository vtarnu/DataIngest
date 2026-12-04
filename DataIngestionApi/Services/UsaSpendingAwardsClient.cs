using System.Net;
using System.Net.Http.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class UsaSpendingAwardsClient(HttpClient httpClient)
{
    private const string ApiEndpoint = "https://api.usaspending.gov/api/v2/search/spending_by_award/";

    public async Task<PostUsaSpendingAwardsResponse> SearchAsync(
        PostUsaSpendingAwardsRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(ApiEndpoint, request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException("USAspending.gov returned an unsuccessful response.", null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<PostUsaSpendingAwardsResponse>(cancellationToken)
            ?? throw new HttpRequestException(
                "USAspending.gov returned an empty awards response.",
                null,
                HttpStatusCode.BadGateway);
    }
}
