using v2.Models;

namespace v2.Scheduling;

/// <summary>
/// Statistics about the queue and service performance.
/// </summary>
public record QueueStats
{
    /// <summary>
    /// Total number of VIP customers served.
    /// </summary>
    public int TotalVipServed { get; init; }

    /// <summary>
    /// Total number of Regular customers served.
    /// </summary>
    public int TotalRegularServed { get; init; }

    /// <summary>
    /// Average wait time for VIP customers.
    /// </summary>
    public TimeSpan AverageVipWait { get; init; }

    /// <summary>
    /// Average wait time for Regular customers.
    /// </summary>
    public TimeSpan AverageRegularWait { get; init; }

    /// <summary>
    /// Current number of VIP tickets in queue.
    /// </summary>
    public int CurrentVipQueueSize { get; init; }

    /// <summary>
    /// Current number of Regular tickets in queue.
    /// </summary>
    public int CurrentRegularQueueSize { get; init; }

    /// <summary>
    /// Actual VIP:Regular serving ratio achieved.
    /// </summary>
    public double ActualRatio { get; init; }

    /// <summary>
    /// Number of times the max-wait override was triggered.
    /// </summary>
    public int MaxWaitOverrides { get; init; }

    /// <summary>
    /// Gets the total number of customers served.
    /// </summary>
    public int TotalServed => TotalVipServed + TotalRegularServed;
}

/// <summary>
/// Defines the contract for a customer service scheduler with multi-counter support.
/// Enhanced in v2 to support fairness guarantees and statistics.
/// </summary>
public interface IScheduler
{
    /// <summary>
    /// Gets the next ticket to be served according to scheduling rules.
    /// </summary>
    /// <param name="counterId">The service counter requesting the next ticket.</param>
    /// <returns>The next ticket to serve, or null if no tickets are waiting.</returns>
    Ticket? GetNextTicket(string counterId);

    /// <summary>
    /// Creates and adds a new ticket to the scheduler.
    /// </summary>
    /// <param name="type">The customer type (VIP or Regular).</param>
    /// <returns>The created ticket.</returns>
    Ticket AddTicket(CustomerType type);

    /// <summary>
    /// Marks a ticket as served and updates its status.
    /// </summary>
    /// <param name="ticketId">The ID of the ticket to mark as served.</param>
    /// <param name="counterId">The service counter that served the ticket.</param>
    void MarkServed(Guid ticketId, string counterId);

    /// <summary>
    /// Gets comprehensive statistics about queue performance and current state.
    /// </summary>
    QueueStats GetStats();
}
