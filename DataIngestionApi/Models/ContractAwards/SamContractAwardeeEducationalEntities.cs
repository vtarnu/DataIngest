using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestionApi.Models;

public sealed class SamContractAwardeeEducationalEntities
{
    [JsonPropertyName("1862LandGrantCollege")]
    public string? LandGrantCollege1862 { get; init; }

    [JsonPropertyName("1890LandGrantCollege")]
    public string? LandGrantCollege1890 { get; init; }

    [JsonPropertyName("1994LandGrantCollege")]
    public string? LandGrantCollege1994 { get; init; }

    [JsonPropertyName("historicallyBlackCollegeOrUniversity")]
    public string? HistoricallyBlackCollegeOrUniversity { get; init; }

    [JsonPropertyName("minorityInstitution")]
    public string? MinorityInstitution { get; init; }

    [JsonPropertyName("privateUniversityOrCollege")]
    public string? PrivateUniversityOrCollege { get; init; }

    [JsonPropertyName("schoolOfForestry")]
    public string? SchoolOfForestry { get; init; }

    [JsonPropertyName("stateControlledInstitutionOfHigherLearning")]
    public string? StateControlledInstitutionOfHigherLearning { get; init; }

    [JsonPropertyName("tribalCollege")]
    public string? TribalCollege { get; init; }

    [JsonPropertyName("veterinaryCollege")]
    public string? VeterinaryCollege { get; init; }

    [JsonPropertyName("alaskanNativeServicingInstitution")]
    public string? AlaskanNativeServicingInstitution { get; init; }

    [JsonPropertyName("nativeHawaiianServicingInstitution")]
    public string? NativeHawaiianServicingInstitution { get; init; }

}
