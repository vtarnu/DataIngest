using AiUsage;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GovernmentDataAssistant.Api.Middleware;

public sealed class AiUsageExceptionHandler(ILogger<AiUsageExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not AiUsageUnavailableException unavailable) return false;
        logger.LogWarning(exception, "AI request deferred: {Reason}", unavailable.Message);
        var status = exception is AiUsageLimitException
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status503ServiceUnavailable;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = "AI processing is temporarily unavailable",
            Detail = unavailable.Message
        }, cancellationToken);
        return true;
    }
}
