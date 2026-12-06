using GovernmentDataAiWorker.Models.AgencyRecommendations;

namespace GovernmentDataAiWorker.Services;

public interface IAgencyRecommendationService
{
    Task<AgencyRecommendationResult> GenerateRecommendationAsync(
        AgencyRecommendationInput input,
        CancellationToken cancellationToken);
}
