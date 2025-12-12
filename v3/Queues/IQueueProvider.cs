using v3.Models;

namespace v3.Queues;

/// <summary>
/// Abstraction for queue storage providers.
/// Implementations can use Redis, in-memory, database, or other backends.
/// All methods are async to support distributed/network-based providers.
/// </summary>
public interface IQueueProvider
{
    /// <summary>
    /// Adds a ticket to the appropriate queue based on customer type.
    /// </summary>
    Task EnqueueAsync(Ticket ticket, CancellationToken ct = default);

    /// <summary>
    /// Removes and returns the next VIP ticket (oldest), or null if empty.
    /// </summary>
    Task<Ticket?> DequeueNextVipAsync(CancellationToken ct = default);

    /// <summary>
    /// Removes and returns the next Regular ticket (oldest), or null if empty.
    /// </summary>
    Task<Ticket?> DequeueNextRegularAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets the current count of VIP tickets in queue.
    /// </summary>
    Task<int> GetVipCountAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets the current count of Regular tickets in queue.
    /// </summary>
    Task<int> GetRegularCountAsync(CancellationToken ct = default);

    /// <summary>
    /// Peeks at the oldest Regular ticket without removing it.
    /// Critical for max-wait fairness checks.
    /// </summary>
    Task<Ticket?> PeekOldestRegularAsync(CancellationToken ct = default);

    /// <summary>
    /// Peeks at the oldest VIP ticket without removing it.
    /// </summary>
    Task<Ticket?> PeekOldestVipAsync(CancellationToken ct = default);
}
