using GovernmentDataAiWorker.Models.OpportunityScores;

namespace GovernmentDataAiWorker.Services;

public interface IOpportunityScoringService
{
    Task<AiOpportunityScoreResult> GenerateScoreAsync(
        AiOpportunityScoreInput input,
        CancellationToken cancellationToken);

    Task<AiOpportunityScoreResult> GenerateScoreAsync(
        CompanyProfileOpportunityScoreInput input,
        CancellationToken cancellationToken);
}
