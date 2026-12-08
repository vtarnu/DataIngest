using GovernmentDataAiWorker.Models.OpportunityProfiles;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public interface IOpportunityProfileService
{
    Task<AiOpportunityProfileResult> GenerateProfileAsync(
        AiOpportunityRecord opportunity,
        CancellationToken cancellationToken);
}
