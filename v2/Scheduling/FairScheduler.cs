using v2.Config;
using v2.Models;
using v2.Queues;

namespace v2.Scheduling;

/// <summary>
/// Fair scheduler implementation with configurable weights and max-wait guarantees.
/// 
/// Key Enhancements over v1:
/// 1. Configurable VIP:Regular weights (not hard-coded 2:1)
/// 2. Max-wait override: Regular customers waiting too long get priority
/// 3. Multi-counter support: tracks which counter serves which ticket
/// 4. Comprehensive statistics: wait times, ratios, override counts
/// 
/// Algorithm:
/// - Maintain VIP counter based on configured weights
/// - Check if oldest Regular has exceeded max wait time → override ratio if yes
/// - Otherwise, enforce weight-based ratio
/// - Track all served tickets for statistics
/// </summary>
public class FairScheduler : IScheduler
{
    private readonly InMemoryQueue _queue;
    private readonly SchedulerConfig _config;
    private readonly Dictionary<Guid, Ticket> _allTickets = new();
    private readonly List<Ticket> _servedTickets = new();
    
    /// <summary>
    /// Tracks how many VIP customers have been served since the last Regular customer.
    /// Range: 0 to VipWeight
    /// </summary>
    private int _vipCountSinceLastRegular = 0;

    /// <summary>
    /// Number of times the max-wait override has been triggered.
    /// </summary>
    private int _maxWaitOverrideCount = 0;

    public FairScheduler(SchedulerConfig? config = null)
    {
        _config = config ?? SchedulerConfig.Default();
        _config.Validate();
        _queue = new InMemoryQueue();
    }

    /// <summary>
    /// Gets the next ticket with fairness guarantees and multi-counter support.
    /// </summary>
    public Ticket? GetNextTicket(string counterId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(counterId);

        // If both queues are empty, nothing to serve
        if (_queue.CountVip == 0 && _queue.CountRegular == 0)
        {
            return null;
        }

        Ticket? ticketToServe = null;

        // Priority 1: Check if oldest Regular has exceeded max wait time (fairness override)
        var oldestRegular = _queue.PeekOldestRegular();
        if (oldestRegular != null && HasExceededMaxWait(oldestRegular))
        {
            // Max-wait override: serve Regular immediately regardless of ratio
            ticketToServe = _queue.DequeueRegular();
            _vipCountSinceLastRegular = 0; // Reset counter
            _maxWaitOverrideCount++;
        }
        // Priority 2: Follow configured weight-based ratio
        else if (_vipCountSinceLastRegular < _config.VipWeight && _queue.CountVip > 0)
        {
            // Serve VIP: we haven't reached the configured weight limit yet
            ticketToServe = _queue.DequeueVip();
            _vipCountSinceLastRegular++;
        }
        else if (_queue.CountRegular > 0)
        {
            // Serve Regular: either we've served enough VIPs or VIP queue is empty
            ticketToServe = _queue.DequeueRegular();
            _vipCountSinceLastRegular = 0; // Reset counter after serving Regular
        }
        else if (_queue.CountVip > 0)
        {
            // Fallback: only VIP customers waiting
            // Continue serving VIPs but maintain counter state for when Regulars arrive
            ticketToServe = _queue.DequeueVip();
            _vipCountSinceLastRegular++;
        }

        // Update ticket status and assign to counter
        if (ticketToServe != null)
        {
            ticketToServe.Status = TicketStatus.Called;
            ticketToServe.CalledAt = DateTimeOffset.UtcNow;
            ticketToServe.CounterId = counterId;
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
    /// Marks a ticket as served and records it for statistics.
    /// </summary>
    public void MarkServed(Guid ticketId, string counterId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(counterId);

        if (!_allTickets.TryGetValue(ticketId, out var ticket))
        {
            throw new InvalidOperationException($"Ticket {ticketId} not found");
        }

        if (ticket.CounterId != counterId)
        {
            throw new InvalidOperationException(
                $"Ticket {ticketId} is assigned to counter {ticket.CounterId}, not {counterId}");
        }

        ticket.Status = TicketStatus.Served;
        ticket.ServedAt = DateTimeOffset.UtcNow;
        _servedTickets.Add(ticket);
    }

    /// <summary>
    /// Gets comprehensive statistics about queue performance.
    /// </summary>
    public QueueStats GetStats()
    {
        var vipServed = _servedTickets.Where(t => t.CustomerType == CustomerType.Vip).ToList();
        var regularServed = _servedTickets.Where(t => t.CustomerType == CustomerType.Regular).ToList();

        var avgVipWait = vipServed.Count > 0
            ? TimeSpan.FromTicks((long)vipServed.Average(t => t.GetWaitTime().Ticks))
            : TimeSpan.Zero;

        var avgRegularWait = regularServed.Count > 0
            ? TimeSpan.FromTicks((long)regularServed.Average(t => t.GetWaitTime().Ticks))
            : TimeSpan.Zero;

        var actualRatio = regularServed.Count > 0
            ? (double)vipServed.Count / regularServed.Count
            : 0;

        return new QueueStats
        {
            TotalVipServed = vipServed.Count,
            TotalRegularServed = regularServed.Count,
            AverageVipWait = avgVipWait,
            AverageRegularWait = avgRegularWait,
            CurrentVipQueueSize = _queue.CountVip,
            CurrentRegularQueueSize = _queue.CountRegular,
            ActualRatio = actualRatio,
            MaxWaitOverrides = _maxWaitOverrideCount
        };
    }

    /// <summary>
    /// Checks if a ticket has exceeded the configured maximum wait time.
    /// </summary>
    private bool HasExceededMaxWait(Ticket ticket)
    {
        var waitTime = ticket.GetWaitTime();
        return waitTime >= _config.MaxRegularWait;
    }

    /// <summary>
    /// Gets the current VIP count since last regular (for testing/debugging).
    /// </summary>
    internal int GetVipCountSinceLastRegular() => _vipCountSinceLastRegular;

    /// <summary>
    /// Gets the max wait override count (for testing/debugging).
    /// </summary>
    internal int GetMaxWaitOverrideCount() => _maxWaitOverrideCount;
}
