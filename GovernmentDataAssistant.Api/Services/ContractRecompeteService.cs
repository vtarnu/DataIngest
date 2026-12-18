using ContractRecompetes;

namespace GovernmentDataAssistant.Api.Services;

public interface IContractRecompeteService
{
    Task<RecompeteState?> GetAsync(Guid awardId, CancellationToken ct);
    Task<bool> RequestAsync(Guid awardId, CancellationToken ct);
}

public sealed class ContractRecompeteService(
    ContractRecompeteQueue queue, IConfiguration configuration) : IContractRecompeteService
{
    public Task<RecompeteState?> GetAsync(Guid awardId, CancellationToken ct) =>
        queue.GetStateAsync(awardId, RecompeteVersion.Model(configuration), ct);

    public Task<bool> RequestAsync(Guid awardId, CancellationToken ct) =>
        queue.RequestAsync(awardId, RecompeteVersion.Model(configuration), ct);
}
