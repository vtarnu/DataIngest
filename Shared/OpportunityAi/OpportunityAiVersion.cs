namespace OpportunityAi;

public static class OpportunityAiVersion
{
    public const string ProfilePrompt = "opportunity-profile-v1";
    public const string ScorePrompt = "opportunity-score-v1";
    public const string CompanyProfilePrompt = "company-profile-v1";
    public const string AgencyRecommendationPrompt = "agency-recommendation-v1";

    public static string Model(IConfiguration configuration)
    {
        var model = ModelOrNull(configuration);
        return !string.IsNullOrWhiteSpace(model) && model.Length <= 200
            ? model
            : throw new InvalidOperationException("Configure the opportunity AI model version (1-200 characters).");
    }

    public static string? ModelOrNull(IConfiguration configuration)
    {
        var model = configuration["OpportunityAi:ModelVersion"] ?? configuration["AzureOpenAI:DeploymentName"];
        return !string.IsNullOrWhiteSpace(model) && model.Length <= 200 ? model : null;
    }

    public static string? ProfileModelOrNull(IConfiguration configuration)
    {
        var model = configuration["ProfileAi:ModelVersion"] ?? configuration["AzureOpenAI:DeploymentName"];
        return !string.IsNullOrWhiteSpace(model) && model.Length <= 200 ? model : null;
    }

    public static string ProfileModel(IConfiguration configuration) =>
        ProfileModelOrNull(configuration)
        ?? throw new InvalidOperationException("Configure the profile AI model version (1-200 characters).");
}
