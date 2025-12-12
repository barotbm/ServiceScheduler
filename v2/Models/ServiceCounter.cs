namespace v2.Models;

/// <summary>
/// Represents the status of a service counter.
/// </summary>
public enum CounterStatus
{
    Idle,   // Counter is available and waiting for next customer
    Busy    // Counter is currently serving a customer
}

/// <summary>
/// Represents a physical or logical service counter where customers are served.
/// Tracks which ticket is currently being served at this counter.
/// </summary>
public class ServiceCounter
{
    /// <summary>
    /// Unique identifier for this service counter (e.g., "Counter-1", "Window-A").
    /// </summary>
    public string Id { get; init; }

    /// <summary>
    /// Current status of the counter.
    /// </summary>
    public CounterStatus Status { get; set; }

    /// <summary>
    /// ID of the ticket currently being served (null if idle).
    /// </summary>
    public Guid? CurrentTicketId { get; set; }

    /// <summary>
    /// When the current service started (null if idle).
    /// </summary>
    public DateTimeOffset? ServiceStartedAt { get; set; }

    /// <summary>
    /// Creates a new service counter in Idle state.
    /// </summary>
    public ServiceCounter(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Counter ID cannot be empty", nameof(id));

        Id = id;
        Status = CounterStatus.Idle;
    }

    /// <summary>
    /// Assigns a ticket to this counter and marks it as busy.
    /// </summary>
    public void AssignTicket(Guid ticketId)
    {
        if (Status == CounterStatus.Busy)
            throw new InvalidOperationException($"Counter {Id} is already busy with ticket {CurrentTicketId}");

        CurrentTicketId = ticketId;
        Status = CounterStatus.Busy;
        ServiceStartedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Completes the current service and returns the counter to idle state.
    /// </summary>
    public void CompleteService()
    {
        CurrentTicketId = null;
        Status = CounterStatus.Idle;
        ServiceStartedAt = null;
    }

    public override string ToString() =>
        Status == CounterStatus.Idle 
            ? $"Counter {Id} - Idle" 
            : $"Counter {Id} - Busy (Ticket: {CurrentTicketId:N})";
}
