using GovernmentDataAiWorker.Models.OpportunityProfiles;
using GovernmentDataAiWorker.Models.Shared;

namespace GovernmentDataAiWorker.Services;

public interface IOpportunityProfileService
{
    Task<OpportunityProfileResult> GenerateProfileAsync(
        OpportunityRecord opportunity,
        CancellationToken cancellationToken);
}
