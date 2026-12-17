using System.Globalization;
using System.Net;
using System.Diagnostics;

namespace GovernmentDataAiWorker.Services;

public sealed class AzureOpenAiRateLimitCoordinator
{
    private readonly object sync = new();
    private DateTimeOffset blockedUntil = DateTimeOffset.MinValue;

    public void Defer(TimeSpan delay)
    {
        lock (sync)
        {
            var until = DateTimeOffset.UtcNow + delay;
            if (until > blockedUntil) blockedUntil = until;
        }
    }

    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            TimeSpan remaining;
            lock (sync) remaining = blockedUntil - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero) return;

            var wait = remaining < TimeSpan.FromSeconds(60) ? remaining : TimeSpan.FromSeconds(60);
            await Task.Delay(wait, cancellationToken);
            if (remaining > wait)
                throw new HttpRequestException("Azure OpenAI requests are paused until the rate limit resets.", null, HttpStatusCode.TooManyRequests);
        }
    }
}

public sealed class AzureOpenAiRateLimitHandler(
    AzureOpenAiRateLimitCoordinator coordinator,
    ILogger<AzureOpenAiRateLimitHandler> logger) : DelegatingHandler
{
    private const int MaxRetries = 3;
    private static readonly TimeSpan MaxAutomaticRetryDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan MaxSupportedDelay = TimeSpan.FromDays(7);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var content = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);
        var elapsed = Stopwatch.StartNew();
        for (var attempt = 0; ; attempt++)
        {
            await coordinator.WaitAsync(cancellationToken);
            using var copy = Clone(request, content);
            var response = await base.SendAsync(copy, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests) return response;

            var delay = RetryDelay(response, attempt);
            coordinator.Defer(delay);
            if (attempt >= MaxRetries || delay > MaxAutomaticRetryDelay || elapsed.Elapsed + delay > MaxAutomaticRetryDelay)
            {
                logger.LogWarning("Azure OpenAI rate limit persists; deferring requests for {RetryDelaySeconds} seconds.", delay.TotalSeconds);
                return response;
            }

            logger.LogWarning("Azure OpenAI rate limited a request; retrying after {RetryDelaySeconds} seconds (retry {Retry} of {MaxRetries}).",
                delay.TotalSeconds, attempt + 1, MaxRetries);
            response.Dispose();
        }
    }

    private TimeSpan RetryDelay(HttpResponseMessage response, int attempt)
    {
        var delay = response.Headers.RetryAfter?.Delta;
        if (response.Headers.RetryAfter?.Date is { } date)
            delay = date - DateTimeOffset.UtcNow;

        foreach (var name in new[] { "retry-after-ms", "x-ms-retry-after-ms" })
        {
            if (!response.Headers.TryGetValues(name, out var values)) continue;
            foreach (var value in values)
            {
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var milliseconds)
                    || !double.IsFinite(milliseconds) || milliseconds <= 0) continue;
                if (milliseconds > MaxSupportedDelay.TotalMilliseconds)
                    logger.LogWarning("Azure OpenAI returned a retry delay longer than seven days; limiting it to seven days.");
                var headerDelay = TimeSpan.FromMilliseconds(Math.Min(milliseconds, MaxSupportedDelay.TotalMilliseconds));
                if (delay is null || headerDelay > delay) delay = headerDelay;
            }
        }

        if (delay is null || delay <= TimeSpan.Zero)
            return TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)) + TimeSpan.FromMilliseconds(Random.Shared.Next(100, 501));
        if (delay > MaxSupportedDelay)
        {
            logger.LogWarning("Azure OpenAI returned a retry delay longer than seven days; limiting it to seven days.");
            return MaxSupportedDelay;
        }
        return delay.Value;
    }

    private static HttpRequestMessage Clone(HttpRequestMessage request, byte[]? content)
    {
        var copy = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Version = request.Version,
            VersionPolicy = request.VersionPolicy
        };
        foreach (var header in request.Headers)
            copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
        foreach (var option in request.Options)
            copy.Options.Set(new HttpRequestOptionsKey<object?>(option.Key), option.Value);
        if (content is not null)
        {
            copy.Content = new ByteArrayContent(content);
            foreach (var header in request.Content!.Headers)
                copy.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        return copy;
    }
}
