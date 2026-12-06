using GovernmentDataAiWorker.Models.OpportunityScores;

namespace GovernmentDataAiWorker.Services;

public interface IOpportunityScoringService
{
    Task<OpportunityScoreResult> GenerateScoreAsync(
        OpportunityScoreInput input,
        CancellationToken cancellationToken);
}
