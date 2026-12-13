using GovernmentDataAssistant.Api.Data;
using GovernmentDataAssistant.Api.Models.Email;

namespace GovernmentDataAssistant.Api.Services;

public sealed class DailyAiDigestBackgroundService(
    EmailSubscriptionRepository repository,
    IAiDigestEmailSender emailSender,
    EmailDigestOptions options,
    ILogger<DailyAiDigestBackgroundService> logger,
    TimeProvider timeProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateOnly? lastRunDate = null;
        var nextRetryUtc = DateTimeOffset.MinValue;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5), timeProvider);
        logger.LogInformation(
            "Daily AI digest service started; scheduled send hour is {DailySendHourUtc}:00 UTC.",
            options.DailySendHourUtc);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = timeProvider.GetUtcNow();
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            if (now.Hour < options.DailySendHourUtc
                || (lastRunDate == today && now < nextRetryUtc))
            {
                continue;
            }

            try
            {
                logger.LogInformation("Checking for due AI email digests at {NowUtc}.", now);
                var sentCount = await SendDueDigestsAsync(stoppingToken);
                logger.LogInformation("AI email digest check completed; {SentCount} email(s) sent.", sentCount);
                lastRunDate = today;
                nextRetryUtc = now.AddHours(1);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The daily AI email digest run failed; it will be retried on the next timer tick.");
            }
        }
    }

    private async Task<int> SendDueDigestsAsync(CancellationToken cancellationToken)
    {
        var sentCount = 0;
        IReadOnlyList<AiDigestDelivery> deliveries;
        do
        {
            deliveries = await repository.ClaimDueAsync(cancellationToken);
            foreach (var delivery in deliveries)
            {
                try
                {
                    await emailSender.SendDailyDigestAsync(
                        delivery.RecipientEmail,
                        delivery.CompanyName,
                        delivery.Opportunities,
                        cancellationToken);
                    await repository.MarkSentAsync(delivery.SubscriptionId, cancellationToken);
                    sentCount++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        "Could not send AI digest for subscription {SubscriptionId}; failure type {ExceptionType}. It will be retried after the claim cooldown.",
                        delivery.SubscriptionId,
                        exception.GetType().Name);
                }
            }
        }
        while (deliveries.Count > 0);

        return sentCount;
    }
}
