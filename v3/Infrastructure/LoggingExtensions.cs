namespace v3.Infrastructure;

/// <summary>
/// Extension methods for structured logging.
/// Provides consistent log formatting and context enrichment.
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Logs a scheduler operation with standard context.
    /// </summary>
    public static void LogSchedulerOperation(
        this ILogger logger,
        string operation,
        Guid? ticketId = null,
        string? counterId = null,
        Dictionary<string, object>? additionalData = null)
    {
        var context = new Dictionary<string, object>
        {
            ["Operation"] = operation,
            ["Timestamp"] = DateTimeOffset.UtcNow
        };

        if (ticketId.HasValue)
            context["TicketId"] = ticketId.Value;

        if (!string.IsNullOrEmpty(counterId))
            context["CounterId"] = counterId;

        if (additionalData != null)
        {
            foreach (var kvp in additionalData)
            {
                context[kvp.Key] = kvp.Value;
            }
        }

        logger.LogInformation("Scheduler operation: {Context}", context);
    }

    /// <summary>
    /// Logs a performance metric with timing information.
    /// </summary>
    public static void LogPerformance(
        this ILogger logger,
        string operation,
        TimeSpan duration,
        bool success = true)
    {
        var level = success ? LogLevel.Debug : LogLevel.Warning;

        logger.Log(
            level,
            "Performance: {Operation} completed in {Duration}ms (Success: {Success})",
            operation,
            duration.TotalMilliseconds,
            success);
    }

    /// <summary>
    /// Logs a health check result.
    /// </summary>
    public static void LogHealthCheck(
        this ILogger logger,
        string component,
        bool healthy,
        string? details = null)
    {
        var level = healthy ? LogLevel.Debug : LogLevel.Error;

        logger.Log(
            level,
            "Health check: {Component} - {Status} {Details}",
            component,
            healthy ? "Healthy" : "Unhealthy",
            details ?? "");
    }
}
