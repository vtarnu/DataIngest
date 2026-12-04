using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardDetails
{
    [JsonPropertyName("dates")]
    public SamContractAwardDates? Dates { get; init; }

    [JsonPropertyName("dollars")]
    public SamContractAwardDollars? Dollars { get; init; }

    [JsonPropertyName("totalContractDollars")]
    public SamContractAwardTotalDollars? TotalContractDollars { get; init; }

    [JsonPropertyName("treasuryAccount")]
    public SamContractAwardTreasuryAccount? TreasuryAccount { get; init; }

    [JsonPropertyName("contractData")]
    public SamContractAwardContractData? ContractData { get; init; }

    [JsonPropertyName("productOrServiceInformation")]
    public SamContractAwardDetailedProductOrServiceInformation? ProductOrServiceInformation { get; init; }

    [JsonPropertyName("competitionInformation")]
    public SamContractAwardDetailedCompetitionInformation? CompetitionInformation { get; init; }

    [JsonPropertyName("preferenceProgramsInformation")]
    public SamContractAwardDetailedPreferenceProgramsInformation? PreferenceProgramsInformation { get; init; }

    [JsonPropertyName("legislativeMandates")]
    public SamContractAwardDetailedLegislativeMandates? LegislativeMandates { get; init; }

    [JsonPropertyName("contractMarketingData")]
    public SamContractAwardContractMarketingData? ContractMarketingData { get; init; }

    [JsonPropertyName("awardeeData")]
    public SamContractAwardeeData? AwardeeData { get; init; }

    [JsonPropertyName("nasaSpecificData")]
    public SamContractAwardNasaSpecificData? NasaSpecificData { get; init; }

    [JsonPropertyName("transactionData")]
    public SamContractAwardTransactionData? TransactionData { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; init; }

}
