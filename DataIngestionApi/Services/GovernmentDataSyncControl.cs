namespace DataIngestionApi.Services;

public sealed class GovernmentDataSyncControl
{
    private readonly object sync = new();
    private TaskCompletionSource stateChanged = CreateSignal();
    private bool isEnabled;

    public bool IsEnabled
    {
        get
        {
            lock (sync)
            {
                return isEnabled;
            }
        }
    }

    public void SetEnabled(bool enabled)
    {
        TaskCompletionSource signal;
        lock (sync)
        {
            if (isEnabled == enabled)
            {
                return;
            }

            isEnabled = enabled;
            signal = stateChanged;
            stateChanged = CreateSignal();
        }

        signal.TrySetResult();
    }

    public Task WaitForEnabledAsync(CancellationToken cancellationToken) => WaitForStateAsync(true, cancellationToken);

    public Task WaitForDisabledAsync(CancellationToken cancellationToken) => WaitForStateAsync(false, cancellationToken);

    private async Task WaitForStateAsync(bool enabled, CancellationToken cancellationToken)
    {
        while (true)
        {
            Task waitTask;
            lock (sync)
            {
                if (isEnabled == enabled)
                {
                    return;
                }

                waitTask = stateChanged.Task;
            }

            await waitTask.WaitAsync(cancellationToken);
        }
    }

    private static TaskCompletionSource CreateSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
