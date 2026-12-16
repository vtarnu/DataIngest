using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace GovernmentDataAssistant.Api.Data;

internal static class DatabaseOperationLog
{
    private const int MaxConnectionOpenAttempts = 6;

    public static async Task<T> ExecuteAsync<T>(
        ILogger logger,
        SqlCommand command,
        CancellationToken cancellationToken,
        Func<SqlCommand, CancellationToken, Task<T>> execute,
        Func<T, int?>? getResultCount = null)
    {
        var storedProcedure = command.CommandText;
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Calling database procedure {StoredProcedure}.", storedProcedure);

        try
        {
            var connection = command.Connection
                ?? throw new InvalidOperationException("The database command has no connection.");
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await connection.OpenAsync(cancellationToken);
                    break;
                }
                catch (SqlException exception) when (exception.IsTransient && attempt < MaxConnectionOpenAttempts)
                {
                    var retryDelay = TimeSpan.FromSeconds(Math.Min(1 << (attempt - 1), 15));
                    logger.LogWarning(
                        exception,
                        "Transient database connection failure {SqlErrorNumber} opening {StoredProcedure}; retrying in {RetryDelayMilliseconds} ms (attempt {Attempt} of {MaxAttempts}).",
                        exception.Number,
                        storedProcedure,
                        retryDelay.TotalMilliseconds,
                        attempt,
                        MaxConnectionOpenAttempts);
                    await Task.Delay(retryDelay, cancellationToken);
                }
            }

            var result = await execute(command, cancellationToken);
            var resultCount = getResultCount?.Invoke(result);
            if (resultCount is { } count)
            {
                logger.LogInformation(
                    "Database procedure {StoredProcedure} completed in {ElapsedMilliseconds} ms and returned {ResultCount} row(s).",
                    storedProcedure,
                    stopwatch.ElapsedMilliseconds,
                    count);
            }
            else
            {
                logger.LogInformation(
                    "Database procedure {StoredProcedure} completed in {ElapsedMilliseconds} ms.",
                    storedProcedure,
                    stopwatch.ElapsedMilliseconds);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation(
                "Database procedure {StoredProcedure} was canceled after {ElapsedMilliseconds} ms.",
                storedProcedure,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Database procedure {StoredProcedure} failed after {ElapsedMilliseconds} ms.",
                storedProcedure,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
