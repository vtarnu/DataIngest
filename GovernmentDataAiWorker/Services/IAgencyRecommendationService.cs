using GovernmentDataAiWorker.Models.AgencyRecommendations;

namespace GovernmentDataAiWorker.Services;

public interface IAgencyRecommendationService
{
    Task<AiAgencyRecommendationResult> GenerateRecommendationAsync(
        AiAgencyRecommendationInput input,
        CancellationToken cancellationToken);
}
