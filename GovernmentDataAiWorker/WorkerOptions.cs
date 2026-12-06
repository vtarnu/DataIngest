using System.ComponentModel.DataAnnotations;

namespace GovernmentDataAiWorker;

public sealed class WorkerOptions
{
    [Range(5, 3600)]
    public int PollIntervalSeconds { get; init; } = 60;

    [Range(1, 500)]
    public int BatchSize { get; init; } = 25;
}
