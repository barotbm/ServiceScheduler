using v1.Models;

namespace v1.Scheduling;

/// <summary>
/// Defines the contract for a customer service scheduler.
/// Implementations must enforce the 2:1 VIP:Regular serving ratio while maintaining fairness.
/// </summary>
public interface IScheduler
{
    /// <summary>
    /// Gets the next ticket to be served according to scheduling rules.
    /// </summary>
    /// <returns>The next ticket to serve, or null if no tickets are waiting.</returns>
    Ticket? GetNextTicket();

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
    void MarkServed(Guid ticketId);

    /// <summary>
    /// Gets the current count of tickets in each queue.
    /// </summary>
    (int vipCount, int regularCount) GetQueueCounts();
}
