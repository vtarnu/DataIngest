using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using DataIngestionApi.Models;

namespace DataIngestionApi.Services;

public sealed class SamContractOpportunitiesClient(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<SamContractOpportunitiesClient> logger)
{
    private const string ApiEndpoint = "https://api.sam.gov/opportunities/v2/search";

    public async Task<GetSamContractOpportunitiesResponse> GetContractOpportunitiesAsync(
        DateTime postedFrom,
        DateTime postedTo,
        int limit,
        int offset,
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
            ["postedFrom"] = postedFrom.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
            ["postedTo"] = postedTo.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
            ["limit"] = limit.ToString(CultureInfo.InvariantCulture),
            ["offset"] = offset.ToString(CultureInfo.InvariantCulture)
        };

        var queryString = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        var requestUri = $"{ApiEndpoint}?{queryString}";
        logger.LogInformation("Sending SAM.gov opportunities request GET {RequestUri}", RedactApiKey(requestUri));
        var requestTimer = System.Diagnostics.Stopwatch.StartNew();
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException("SAM.gov returned an unsuccessful response.", null, response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<GetSamContractOpportunitiesResponse>(cancellationToken)
            ?? throw new HttpRequestException("SAM.gov returned an empty opportunities response.", null, HttpStatusCode.BadGateway);
        logger.LogInformation(
            "SAM.gov opportunities response returned {RecordCount} records (offset {Offset}, limit {Limit}, total {TotalRecords}) in {ElapsedMilliseconds} ms",
            result.OpportunitiesData.Count, result.Offset, result.Limit, result.TotalRecords, requestTimer.ElapsedMilliseconds);
        return result;
    }

    public async Task<GetSamContractOpportunitiesResponse> GetContractOpportunitiesAsync(
        GetSamContractOpportunitiesInput input,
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
            ["postedFrom"] = input.PostedFrom!.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            ["postedTo"] = input.PostedTo!.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            ["limit"] = input.Limit.ToString(CultureInfo.InvariantCulture),
            ["offset"] = input.Offset.ToString(CultureInfo.InvariantCulture)
        };

        AddIfPresent(query, "ptype", input.ProcurementType);
        AddIfPresent(query, "solnum", input.SolicitationNumber);
        AddIfPresent(query, "noticeid", input.NoticeId);
        AddIfPresent(query, "title", input.Title);
        AddIfPresent(query, "state", input.State);
        AddIfPresent(query, "zip", input.Zip);
        AddIfPresent(query, "organizationCode", input.OrganizationCode);
        AddIfPresent(query, "organizationName", input.OrganizationName);
        AddIfPresent(query, "deptname", input.DepartmentName);
        AddIfPresent(query, "subtier", input.SubtierName);
        AddIfPresent(query, "status", input.Status);
        AddIfPresent(query, "typeOfSetAside", input.TypeOfSetAside);
        AddIfPresent(query, "typeOfSetAsideDescription", input.TypeOfSetAsideDescription);
        AddIfPresent(query, "ncode", input.NaicsCode);
        AddIfPresent(query, "ccode", input.ClassificationCode);

        if (input.ResponseDeadlineFrom.HasValue && input.ResponseDeadlineTo.HasValue)
        {
            query["rdlfrom"] = input.ResponseDeadlineFrom.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
            query["rdlto"] = input.ResponseDeadlineTo.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
        }

        var queryString = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        var requestUri = $"{ApiEndpoint}?{queryString}";
        logger.LogInformation("Sending SAM.gov opportunities request GET {RequestUri}", RedactApiKey(requestUri));
        var requestTimer = System.Diagnostics.Stopwatch.StartNew();
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException("SAM.gov returned an unsuccessful response.", null, response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<GetSamContractOpportunitiesResponse>(cancellationToken)
            ?? throw new HttpRequestException("SAM.gov returned an empty opportunities response.", null, HttpStatusCode.BadGateway);
        logger.LogInformation(
            "SAM.gov opportunities response returned {RecordCount} records (offset {Offset}, limit {Limit}, total {TotalRecords}) in {ElapsedMilliseconds} ms",
            result.OpportunitiesData.Count, result.Offset, result.Limit, result.TotalRecords, requestTimer.ElapsedMilliseconds);
        return result;
    }

    private static string RedactApiKey(string requestUri) =>
        System.Text.RegularExpressions.Regex.Replace(requestUri, "([?&]api_key=)[^&]*", "$1[REDACTED]", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static void AddIfPresent(IDictionary<string, string> query, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query[name] = value;
        }
    }
}
