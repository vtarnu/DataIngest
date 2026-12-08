namespace GovernmentDataAiWorker.Models.OpportunityProfiles;

public sealed record AiOpportunityProfile(
    Guid OpportunityId,
    string Summary,
    string KeywordsJson,
    string RequiredCapabilitiesJson,
    string RecommendedBusinessTypesJson,
    int ComplexityScore,
    string EstimatedContractSizeCategory);
