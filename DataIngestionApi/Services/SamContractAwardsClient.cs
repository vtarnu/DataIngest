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
        CancellationToken cancellationToken)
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

        AddIfPresent(query, "q", input.Query);
        AddIfPresent(query, "piid", input.Piid);
        AddIfPresent(query, "awardOrIDV", input.AwardOrIdv);
        AddIfPresent(query, "awardOrIDVTypeCode", input.AwardOrIdvTypeCode);
        AddIfPresent(query, "naicsCode", input.NaicsCode);
        AddIfPresent(query, "awardeeCageCode", input.AwardeeCageCode);
        AddIfPresent(query, "awardeeUniqueEntityId", input.AwardeeUniqueEntityId);
        AddIfPresent(query, "awardeeLegalBusinessName", input.AwardeeLegalBusinessName);
        AddIfPresent(query, "contractingDepartmentName", input.ContractingDepartmentName);
        AddIfPresent(query, "contractingSubtierName", input.ContractingSubtierName);
        AddIfPresent(query, "contractingOfficeCode", input.ContractingOfficeCode);
        AddIfPresent(query, "dateSigned", input.DateSigned);
        AddIfPresent(query, "fiscalYear", input.FiscalYear);
        AddIfPresent(query, "includeSections", input.IncludeSections);

        if (input.DeletedStatus)
        {
            query["deletedStatus"] = "yes";
        }

        var queryString = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        using var response = await httpClient.GetAsync($"{ApiEndpoint}?{queryString}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException("SAM.gov contract-awards API returned an unsuccessful response.", null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<GetSamContractAwardsResponse>(cancellationToken)
            ?? throw new HttpRequestException(
                "SAM.gov returned an empty contract-awards response.",
                null,
                HttpStatusCode.BadGateway);
    }

    private static void AddIfPresent(IDictionary<string, string> query, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query[name] = value;
        }
    }
}
