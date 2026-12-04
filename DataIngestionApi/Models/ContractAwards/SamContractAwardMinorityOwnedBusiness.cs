using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardMinorityOwnedBusiness
{
    [JsonPropertyName("minorityOwnedBusiness")]
    public string? MinorityOwnedBusiness { get; init; }

    [JsonPropertyName("asianPacificAmericanOwned")]
    public string? AsianPacificAmericanOwned { get; init; }

    [JsonPropertyName("blackAmericanOwned")]
    public string? BlackAmericanOwned { get; init; }

    [JsonPropertyName("hispanicAmericanOwned")]
    public string? HispanicAmericanOwned { get; init; }

    [JsonPropertyName("nativeAmericanOwned")]
    public string? NativeAmericanOwned { get; init; }

    [JsonPropertyName("subcontinentAsianAsianIndianAmericanOwned")]
    public string? SubcontinentAsianAsianIndianAmericanOwned { get; init; }

    [JsonPropertyName("individualOrConcernOtherThanOneOfThePreceding")]
    public string? IndividualOrConcernOtherThanOneOfThePreceding { get; init; }

}
