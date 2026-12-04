using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class UsaSpendingAwardsClient(HttpClient httpClient)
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
        using var response = await httpClient.PostAsJsonAsync(ApiEndpoint, request, RequestJsonOptions, cancellationToken);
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
