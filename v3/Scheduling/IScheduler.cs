using v3.Models;

namespace v3.Scheduling;

/// <summary>
/// Statistics about the queue and service performance.
/// </summary>
public record QueueStats
{
    public int TotalVipServed { get; init; }
    public int TotalRegularServed { get; init; }
    public TimeSpan AverageVipWait { get; init; }
    public TimeSpan AverageRegularWait { get; init; }
    public int CurrentVipQueueSize { get; init; }
    public int CurrentRegularQueueSize { get; init; }
    public double ActualRatio { get; init; }
    public int MaxWaitOverrides { get; init; }
    public int TotalServed => TotalVipServed + TotalRegularServed;
}

/// <summary>
/// Async scheduler interface for production environments.
/// All operations are async to support distributed state management.
/// </summary>
public interface IScheduler
{
    /// <summary>
    /// Gets the next ticket to be served according to scheduling rules.
    /// </summary>
    Task<Ticket?> GetNextTicketAsync(string counterId, CancellationToken ct = default);

    /// <summary>
    /// Creates and adds a new ticket to the scheduler.
    /// </summary>
    Task<Ticket> AddTicketAsync(CustomerType type, CancellationToken ct = default);

    /// <summary>
    /// Marks a ticket as served and updates its status.
    /// </summary>
    Task MarkServedAsync(Guid ticketId, string counterId, CancellationToken ct = default);

    /// <summary>
    /// Gets comprehensive statistics about queue performance.
    /// </summary>
    Task<QueueStats> GetStatsAsync(CancellationToken ct = default);
}
