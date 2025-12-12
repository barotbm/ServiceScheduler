using v1.Models;
using v1.Queues;

namespace v1.Scheduling;

/// <summary>
/// Simple scheduler implementation that enforces a 2:1 VIP:Regular serving ratio.
/// 
/// Algorithm:
/// - Serve up to 2 VIP customers consecutively
/// - Then serve 1 Regular customer
/// - Repeat the pattern
/// 
/// Special cases:
/// - If only one queue has customers, serve from that queue
/// - Counter resets when switching from VIP to Regular
/// - Maintains fairness by strict adherence to the ratio
/// </summary>
public class SimpleScheduler : IScheduler
{
    private readonly InMemoryQueue _queue;
    private readonly Dictionary<Guid, Ticket> _allTickets = new();

    /// <summary>
    /// Tracks how many VIP customers have been served since the last Regular customer.
    /// Range: 0-2
    /// - 0: Just served a Regular (or initial state)
    /// - 1: Served 1 VIP since last Regular
    /// - 2: Served 2 VIPs since last Regular (should serve Regular next if available)
    /// </summary>
    private int _vipCountSinceLastRegular = 0;

    public SimpleScheduler()
    {
        _queue = new InMemoryQueue();
    }

    /// <summary>
    /// Gets the next ticket according to the 2:1 VIP:Regular ratio.
    /// </summary>
    public Ticket? GetNextTicket()
    {
        // If both queues are empty, nothing to serve
        if (_queue.CountVip == 0 && _queue.CountRegular == 0)
        {
            return null;
        }

        Ticket? ticketToServe = null;

        // Decision logic: enforce 2:1 ratio with fallback to available queue
        if (_vipCountSinceLastRegular < 2 && _queue.CountVip > 0)
        {
            // Serve VIP: we haven't reached the limit of 2 VIPs yet
            ticketToServe = _queue.DequeueVip();
            _vipCountSinceLastRegular++;
        }
        else if (_queue.CountRegular > 0)
        {
            // Serve Regular: either we've served 2 VIPs or VIP queue is empty
            ticketToServe = _queue.DequeueRegular();
            _vipCountSinceLastRegular = 0; // Reset counter after serving Regular
        }
        else if (_queue.CountVip > 0)
        {
            // Fallback: only VIP customers waiting (no Regular to enforce ratio)
            // Continue serving VIPs but don't reset counter
            // This maintains the counter state for when Regular customers arrive
            ticketToServe = _queue.DequeueVip();
            _vipCountSinceLastRegular++;
        }

        // Update ticket status
        if (ticketToServe != null)
        {
            ticketToServe.Status = TicketStatus.Called;
            ticketToServe.CalledAt = DateTimeOffset.UtcNow;
        }

        return ticketToServe;
    }

    /// <summary>
    /// Creates a new ticket and adds it to the appropriate queue.
    /// </summary>
    public Ticket AddTicket(CustomerType type)
    {
        var ticket = new Ticket(type);
        _allTickets[ticket.Id] = ticket;
        _queue.Enqueue(ticket);
        return ticket;
    }

    /// <summary>
    /// Marks a ticket as served and records the completion time.
    /// </summary>
    public void MarkServed(Guid ticketId)
    {
        if (_allTickets.TryGetValue(ticketId, out var ticket))
        {
            ticket.Status = TicketStatus.Served;
            ticket.ServedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            throw new InvalidOperationException($"Ticket {ticketId} not found");
        }
    }

    /// <summary>
    /// Gets the current queue counts for monitoring.
    /// </summary>
    public (int vipCount, int regularCount) GetQueueCounts()
    {
        return (_queue.CountVip, _queue.CountRegular);
    }

    /// <summary>
    /// Gets the current VIP count since last regular (for testing/debugging).
    /// </summary>
    internal int GetVipCountSinceLastRegular() => _vipCountSinceLastRegular;
}
