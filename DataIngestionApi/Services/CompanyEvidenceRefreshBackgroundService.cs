namespace DataIngestionApi.Services;

public sealed class CompanyEvidenceRefreshBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<CompanyEvidenceRefreshBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(5);
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var hasMore = await scope.ServiceProvider.GetRequiredService<GovernmentDataRepository>()
                    .QueueChangedCompanyEvidenceAsync(stoppingToken);
                if (hasMore)
                    delay = TimeSpan.FromSeconds(1);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not queue changed company evidence; retrying in five minutes.");
                delay = TimeSpan.FromMinutes(5);
            }

            await Task.Delay(delay, stoppingToken);
        }
    }
}
