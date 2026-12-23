using System.Net;
using GovernmentDataAssistant.Api.Data;

namespace GovernmentDataAssistant.Api.Services;

public sealed class SamEntityRefreshBackgroundService(
    SamEntityRepository repository,
    SamEntityVerificationService verification,
    IConfiguration configuration,
    ILogger<SamEntityRefreshBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var dailyLimit = configuration.GetValue("SamEntityRefresh:DailyLimit", 1000);
        if (dailyLimit is < 1 or > 1000)
            throw new InvalidOperationException("Configure SamEntityRefresh:DailyLimit between 1 and 1000.");
        if (string.IsNullOrWhiteSpace(configuration["SAM_API_KEY"]))
        {
            logger.LogError("SAM registration refresh is disabled because SAM_API_KEY is not configured.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromMinutes(5);
            try
            {
                var claim = await repository.ClaimRefreshAsync(dailyLimit, stoppingToken);
                if (claim is not null)
                {
                    delay = TimeSpan.Zero;
                    var retryMinutes = 720;
                    try
                    {
                        var result = await verification.VerifyAsync(claim.Uei, stoppingToken, claim);
                        if (!result.Found)
                        {
                            logger.LogWarning("SAM registration refresh returned no matching entity for {SamEntityId}.", claim.SamEntityId);
                            if (!await repository.RecordNoMatchAsync(claim, stoppingToken))
                                logger.LogWarning("SAM registration no-match result was superseded for {SamEntityId}.", claim.SamEntityId);
                        }
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        logger.LogWarning("SAM registration refresh was rate limited; retrying after one hour.");
                        retryMinutes = 60;
                        delay = TimeSpan.FromHours(1);
                    }
                    catch (Exception exception)
                    {
                        logger.LogError(exception, "SAM registration refresh failed for {SamEntityId}.", claim.SamEntityId);
                        retryMinutes = 60;
                        delay = TimeSpan.FromMinutes(5);
                    }

                    if (!await repository.ReleaseRefreshAsync(claim, retryMinutes, stoppingToken))
                        logger.LogWarning("SAM registration refresh lease expired for {SamEntityId}.", claim.SamEntityId);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not process the SAM registration refresh queue.");
                delay = TimeSpan.FromMinutes(5);
            }

            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, stoppingToken);
        }
    }
}
