using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class PostUsaSpendingAwardsFilters
{
    [JsonPropertyName("keywords")]
    public IReadOnlyList<string>? Keywords { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("time_period")]
    public IReadOnlyList<PostUsaSpendingAwardsTimePeriod>? TimePeriod { get; init; }

    [JsonPropertyName("place_of_performance_scope")]
    public string? PlaceOfPerformanceScope { get; init; }

    [JsonPropertyName("place_of_performance_locations")]
    public IReadOnlyList<PostUsaSpendingAwardsLocation>? PlaceOfPerformanceLocations { get; init; }

    [JsonPropertyName("agencies")]
    public IReadOnlyList<PostUsaSpendingAwardsAgency>? Agencies { get; init; }

    [JsonPropertyName("recipient_search_text")]
    public IReadOnlyList<string>? RecipientSearchText { get; init; }

    [JsonPropertyName("recipient_scope")]
    public string? RecipientScope { get; init; }

    [JsonPropertyName("recipient_locations")]
    public IReadOnlyList<PostUsaSpendingAwardsLocation>? RecipientLocations { get; init; }

    [JsonPropertyName("recipient_type_names")]
    public IReadOnlyList<string>? RecipientTypeNames { get; init; }

    [Required]
    [MinLength(1)]
    [JsonPropertyName("award_type_codes")]
    public required IReadOnlyList<string> AwardTypeCodes { get; init; }

    [JsonPropertyName("award_ids")]
    public IReadOnlyList<string>? AwardIds { get; init; }

    [JsonPropertyName("award_amounts")]
    public IReadOnlyList<PostUsaSpendingAwardsAmountRange>? AwardAmounts { get; init; }

    [JsonPropertyName("program_numbers")]
    public IReadOnlyList<string>? ProgramNumbers { get; init; }

    [JsonPropertyName("naics_codes")]
    public JsonElement? NaicsCodes { get; init; }

    [JsonPropertyName("tas_codes")]
    public JsonElement? TasCodes { get; init; }

    [JsonPropertyName("psc_codes")]
    public JsonElement? PscCodes { get; init; }

    [JsonPropertyName("contract_pricing_type_codes")]
    public IReadOnlyList<string>? ContractPricingTypeCodes { get; init; }

    [JsonPropertyName("set_aside_type_codes")]
    public IReadOnlyList<string>? SetAsideTypeCodes { get; init; }

    [JsonPropertyName("extent_competed_type_codes")]
    public IReadOnlyList<string>? ExtentCompetedTypeCodes { get; init; }

    [JsonPropertyName("treasury_account_components")]
    public IReadOnlyList<PostUsaSpendingAwardsTreasuryAccountComponents>? TreasuryAccountComponents { get; init; }

    [JsonPropertyName("program_activities")]
    public IReadOnlyList<PostUsaSpendingAwardsProgramActivity>? ProgramActivities { get; init; }

    [JsonPropertyName("object_classes")]
    public IReadOnlyList<string>? ObjectClasses { get; init; }

    [JsonPropertyName("def_codes")]
    public IReadOnlyList<string>? DefCodes { get; init; }

    [JsonPropertyName("award_unique_id")]
    public string? AwardUniqueId { get; init; }
}
