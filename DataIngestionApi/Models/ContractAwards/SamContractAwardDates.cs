using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDates
{
    [JsonPropertyName("dateSigned")]
    public string? DateSigned { get; init; }

    [JsonPropertyName("periodOfPerformanceStartDate")]
    public string? PeriodOfPerformanceStartDate { get; init; }

    [JsonPropertyName("currentCompletionDate")]
    public string? CurrentCompletionDate { get; init; }

    [JsonPropertyName("ultimateCompletionDate")]
    public string? UltimateCompletionDate { get; init; }

    [JsonPropertyName("lastDateToOrder")]
    public string? LastDateToOrder { get; init; }

    [JsonPropertyName("fiscalYear")]
    public string? FiscalYear { get; init; }

}
