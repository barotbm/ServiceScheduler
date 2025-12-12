using v3.Models;

namespace v3.Observability;

/// <summary>
/// Records metrics for monitoring and observability.
/// Provides hooks for integration with metrics backends (Prometheus, Application Insights, etc.).
/// 
/// TODO: Integrate with actual metrics provider:
/// - Prometheus: Use prometheus-net to expose /metrics endpoint
/// - Application Insights: Use ApplicationInsights SDK
/// - StatsD/DataDog: Use DogStatsD client
/// - Custom: Implement IMetricsProvider interface
/// </summary>
public class MetricsRecorder
{
    private readonly ILogger<MetricsRecorder> _logger;

    // In-memory counters for demonstration
    // TODO: Replace with actual metrics backend
    private long _ticketsCreated = 0;
    private long _ticketsCalled = 0;
    private long _ticketsServed = 0;
    private long _maxWaitOverrides = 0;
    private long _errors = 0;

    public MetricsRecorder(ILogger<MetricsRecorder> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Records when a new ticket is created.
    /// </summary>
    public void RecordTicketCreated(Ticket ticket)
    {
        Interlocked.Increment(ref _ticketsCreated);

        _logger.LogDebug(
            "Metric: TicketCreated - Type={CustomerType}, TicketId={TicketId}",
            ticket.CustomerType,
            ticket.Id);

        // TODO: Push to metrics backend
        // Example: _metricsClient.Increment("scheduler.tickets.created", tags: new[] { $"type:{ticket.CustomerType}" });
    }

    /// <summary>
    /// Records when a ticket is called for service.
    /// </summary>
    public void RecordTicketCalled(Ticket ticket, bool isMaxWaitOverride)
    {
        Interlocked.Increment(ref _ticketsCalled);

        if (isMaxWaitOverride)
        {
            Interlocked.Increment(ref _maxWaitOverrides);
        }

        _logger.LogDebug(
            "Metric: TicketCalled - Type={CustomerType}, WaitTime={WaitTime}s, Override={IsOverride}",
            ticket.CustomerType,
            ticket.GetWaitTime().TotalSeconds,
            isMaxWaitOverride);

        // TODO: Push to metrics backend
        // Example: _metricsClient.Histogram("scheduler.wait_time", ticket.GetWaitTime().TotalSeconds, tags: ...);
    }

    /// <summary>
    /// Records when a ticket service is completed.
    /// </summary>
    public void RecordTicketServed(Ticket ticket)
    {
        Interlocked.Increment(ref _ticketsServed);

        var totalTime = ticket.ServedAt.HasValue 
            ? (ticket.ServedAt.Value - ticket.CreatedAt).TotalSeconds 
            : 0;

        _logger.LogDebug(
            "Metric: TicketServed - Type={CustomerType}, TotalTime={TotalTime}s",
            ticket.CustomerType,
            totalTime);

        // TODO: Push to metrics backend
    }

    /// <summary>
    /// Records when a wait time is measured.
    /// </summary>
    public void RecordWaitTime(CustomerType type, TimeSpan waitTime)
    {
        _logger.LogDebug(
            "Metric: WaitTime - Type={Type}, Duration={Duration}s",
            type,
            waitTime.TotalSeconds);

        // TODO: Push to metrics backend as histogram
    }

    /// <summary>
    /// Records when an error occurs.
    /// </summary>
    public void RecordError(string context, Exception ex)
    {
        Interlocked.Increment(ref _errors);

        _logger.LogError(
            ex,
            "Metric: Error - Context={Context}, ErrorType={ErrorType}",
            context,
            ex.GetType().Name);

        // TODO: Push to metrics backend
        // Example: _metricsClient.Increment("scheduler.errors", tags: new[] { $"context:{context}", $"type:{ex.GetType().Name}" });
    }

    /// <summary>
    /// Gets current metric values (for demonstration/debugging).
    /// In production, metrics would be scraped from the backend, not retrieved via method calls.
    /// </summary>
    public MetricsSummary GetCurrentMetrics()
    {
        return new MetricsSummary
        {
            TicketsCreated = Interlocked.Read(ref _ticketsCreated),
            TicketsCalled = Interlocked.Read(ref _ticketsCalled),
            TicketsServed = Interlocked.Read(ref _ticketsServed),
            MaxWaitOverrides = Interlocked.Read(ref _maxWaitOverrides),
            Errors = Interlocked.Read(ref _errors)
        };
    }
}

/// <summary>
/// Summary of current metric values.
/// </summary>
public record MetricsSummary
{
    public long TicketsCreated { get; init; }
    public long TicketsCalled { get; init; }
    public long TicketsServed { get; init; }
    public long MaxWaitOverrides { get; init; }
    public long Errors { get; init; }
}
