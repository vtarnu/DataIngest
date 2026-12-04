using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class SamContractAwardsClient(HttpClient httpClient, IConfiguration configuration)
{
    private const string ApiEndpoint = "https://api.sam.gov/contract-awards/v1/search";

    public async Task<GetSamContractAwardsResponse> GetSamContractAwardsAsync(
        GetSamContractAwardsInput input,
        CancellationToken cancellationToken,
        string? apiRoles = null)
    {
        using var request = CreateRequest(input, apiRoles);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        EnsureSuccessStatusCode(response);
        EnsureMediaType(response, "application/json");

        return await response.Content.ReadFromJsonAsync<GetSamContractAwardsResponse>(cancellationToken)
            ?? throw new HttpRequestException(
                "SAM.gov returned an empty contract-awards response.",
                null,
                HttpStatusCode.BadGateway);
    }

    public async Task<string> GetSamContractAwardsCsvAsync(
        GetSamContractAwardsInput input,
        CancellationToken cancellationToken,
        string? apiRoles = null)
    {
        using var request = CreateRequest(input, apiRoles);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        EnsureSuccessStatusCode(response);
        EnsureMediaType(response, "text/csv");
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private HttpRequestMessage CreateRequest(GetSamContractAwardsInput input, string? apiRoles)
    {
        var apiKey = configuration["SAM_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Configure the SAM_API_KEY environment variable with a SAM.gov public API key.");
        }

        var query = new Dictionary<string, string>
        {
            ["api_key"] = apiKey,
            ["limit"] = input.Limit.ToString(CultureInfo.InvariantCulture),
            ["offset"] = input.Offset.ToString(CultureInfo.InvariantCulture)
        };

        foreach (var property in typeof(GetSamContractAwardsInput).GetProperties())
        {
            var parameter = property.GetCustomAttributes(typeof(SamContractAwardsQueryAttribute), false)
                .Cast<SamContractAwardsQueryAttribute>()
                .SingleOrDefault();
            if (parameter is null)
            {
                continue;
            }

            var value = property.GetValue(input);
            if (value is string text && !string.IsNullOrWhiteSpace(text))
            {
                query[parameter.Name] = text;
            }
        }

        var queryString = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        var request = new HttpRequestMessage(HttpMethod.Get, $"{ApiEndpoint}?{queryString}");
        request.Headers.Accept.ParseAdd(
            string.Equals(input.Format, "csv", StringComparison.OrdinalIgnoreCase) ? "text/csv" : "application/json");
        if (!string.IsNullOrWhiteSpace(apiRoles))
        {
            request.Headers.Add("x-Api-Roles", apiRoles);
        }

        return request;
    }

    private static void EnsureSuccessStatusCode(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException("SAM.gov contract-awards API returned an unsuccessful response.", null, response.StatusCode);
        }
    }

    private static void EnsureMediaType(HttpResponseMessage response, string expectedMediaType)
    {
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, expectedMediaType, StringComparison.OrdinalIgnoreCase))
        {
            throw new HttpRequestException(
                $"SAM.gov returned an unexpected contract-awards media type; expected {expectedMediaType}.",
                null,
                HttpStatusCode.BadGateway);
        }
    }
}
