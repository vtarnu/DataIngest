namespace GovernmentDataAiWorker.Models.OpportunityProfiles;

public sealed record AIOpportunityProfile(
    Guid OpportunityId,
    string Summary,
    string KeywordsJson,
    string RequiredCapabilitiesJson,
    string RecommendedBusinessTypesJson,
    int ComplexityScore,
    string EstimatedContractSizeCategory);
