using ContractSummaries;

namespace GovernmentDataAssistant.Api.Services;

public interface IContractSummaryService
{
    Task<IReadOnlyList<AwardSearchResult>> SearchAsync(string source, string prefix, CancellationToken ct);
    Task<ContractAwardResponse?> GetAsync(string source, Guid id, CancellationToken ct);
    Task<ContractSummaryRequestResult> RequestAsync(string source, Guid id, CancellationToken ct);
}

/// <summary>Source facts and the current summary status for an award.</summary>
public sealed record ContractAwardResponse(AwardFacts Award, SummaryState Summary);

public enum ContractSummaryRequestResult { Accepted, NotFound, Unverified, VerificationUnavailable, Changed }

public sealed class ContractSummaryService(
    ContractSummaryRepository repository,
    UsaSpendingContractVerifier verifier,
    IConfiguration configuration,
    ILogger<ContractSummaryService> logger) : IContractSummaryService
{
    private string Model => ContractSummaryVersion.Model(configuration);

    public Task<IReadOnlyList<AwardSearchResult>> SearchAsync(string source, string prefix, CancellationToken ct) =>
        repository.SearchAsync(source, prefix, ct);

    public async Task<ContractAwardResponse?> GetAsync(string source, Guid id, CancellationToken ct)
    {
        var current = await repository.GetCurrentAsync(source, id, Model, ct);
        return current is null ? null : new(current.Value.Facts, current.Value.State);
    }

    public async Task<ContractSummaryRequestResult> RequestAsync(string source, Guid id, CancellationToken ct)
    {
        var facts = await repository.GetAwardAsync(source, id, ct);
        if (facts is null) return ContractSummaryRequestResult.NotFound;
        if (source == "usaspending")
        {
            try
            {
                if (!await verifier.IsContractAsync(facts, ct))
                    return ContractSummaryRequestResult.Unverified;
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "USAspending verification failed for award {AwardId}.", id);
                return ContractSummaryRequestResult.VerificationUnavailable;
            }
            catch (TaskCanceledException exception) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(exception, "USAspending verification timed out for award {AwardId}.", id);
                return ContractSummaryRequestResult.VerificationUnavailable;
            }
        }
        return await repository.RequestAsync(facts, Model, ct)
            ? ContractSummaryRequestResult.Accepted : ContractSummaryRequestResult.Changed;
    }
}
