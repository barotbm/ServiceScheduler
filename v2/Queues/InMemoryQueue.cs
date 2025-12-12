using v2.Models;

namespace v2.Queues;

/// <summary>
/// In-memory queue implementation for managing VIP and Regular customer tickets.
/// Enhanced in v2 to support peek operations for fairness checking.
/// Thread-safety: Not thread-safe. Use external synchronization if needed.
/// </summary>
public class InMemoryQueue
{
    private readonly Queue<Ticket> _vipQueue = new();
    private readonly Queue<Ticket> _regularQueue = new();

    /// <summary>
    /// Number of VIP tickets currently waiting.
    /// </summary>
    public int CountVip => _vipQueue.Count;

    /// <summary>
    /// Number of Regular tickets currently waiting.
    /// </summary>
    public int CountRegular => _regularQueue.Count;

    /// <summary>
    /// Total number of tickets across both queues.
    /// </summary>
    public int TotalCount => CountVip + CountRegular;

    /// <summary>
    /// Adds a ticket to the appropriate queue based on customer type.
    /// </summary>
    /// <param name="ticket">The ticket to enqueue.</param>
    public void Enqueue(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        if (ticket.Status != TicketStatus.Waiting)
        {
            throw new InvalidOperationException(
                $"Can only enqueue tickets with Waiting status. Ticket {ticket.Id} has status {ticket.Status}");
        }

        switch (ticket.CustomerType)
        {
            case CustomerType.Vip:
                _vipQueue.Enqueue(ticket);
                break;
            case CustomerType.Regular:
                _regularQueue.Enqueue(ticket);
                break;
            default:
                throw new ArgumentException($"Unknown customer type: {ticket.CustomerType}");
        }
    }

    /// <summary>
    /// Removes and returns the next VIP ticket, or null if VIP queue is empty.
    /// </summary>
    public Ticket? DequeueVip()
    {
        return _vipQueue.Count > 0 ? _vipQueue.Dequeue() : null;
    }

    /// <summary>
    /// Removes and returns the next Regular ticket, or null if Regular queue is empty.
    /// </summary>
    public Ticket? DequeueRegular()
    {
        return _regularQueue.Count > 0 ? _regularQueue.Dequeue() : null;
    }

    /// <summary>
    /// Returns the oldest VIP ticket without removing it, or null if queue is empty.
    /// Used for fairness calculations and monitoring.
    /// </summary>
    public Ticket? PeekOldestVip()
    {
        return _vipQueue.Count > 0 ? _vipQueue.Peek() : null;
    }

    /// <summary>
    /// Returns the oldest Regular ticket without removing it, or null if queue is empty.
    /// Critical for max-wait-time fairness checks.
    /// </summary>
    public Ticket? PeekOldestRegular()
    {
        return _regularQueue.Count > 0 ? _regularQueue.Peek() : null;
    }

    /// <summary>
    /// Clears all tickets from both queues. Primarily for testing.
    /// </summary>
    public void Clear()
    {
        _vipQueue.Clear();
        _regularQueue.Clear();
    }
}
