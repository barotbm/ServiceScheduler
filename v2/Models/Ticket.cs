namespace v2.Models;

/// <summary>
/// Represents the type of customer in the system.
/// VIP customers have priority over Regular customers based on configured weights.
/// </summary>
public enum CustomerType
{
    Vip,
    Regular
}

/// <summary>
/// Represents the current status of a ticket in the service flow.
/// </summary>
public enum TicketStatus
{
    Waiting,    // Ticket created, customer in queue
    Called,     // Ticket has been called for service at a specific counter
    Served,     // Customer has been served
    NoShow      // Customer didn't respond when called
}

/// <summary>
/// Represents a service ticket for a customer.
/// Enhanced in v2 to track service counter assignment.
/// </summary>
public class Ticket
{
    /// <summary>
    /// Unique identifier for this ticket.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// The type of customer (VIP or Regular).
    /// </summary>
    public CustomerType CustomerType { get; init; }

    /// <summary>
    /// Current status of the ticket.
    /// </summary>
    public TicketStatus Status { get; set; }

    /// <summary>
    /// When the ticket was created (customer joined queue).
    /// </summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// When the ticket was called for service (null if not yet called).
    /// </summary>
    public DateTimeOffset? CalledAt { get; set; }

    /// <summary>
    /// When the service was completed (null if not yet served).
    /// </summary>
    public DateTimeOffset? ServedAt { get; set; }

    /// <summary>
    /// The service counter ID where this ticket is being/was served (null if not yet called).
    /// </summary>
    public string? CounterId { get; set; }

    /// <summary>
    /// Creates a new ticket with initial state.
    /// </summary>
    public Ticket(CustomerType customerType)
    {
        Id = Guid.NewGuid();
        CustomerType = customerType;
        Status = TicketStatus.Waiting;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Constructor for creating tickets with specific properties (used for testing).
    /// </summary>
    public Ticket(Guid id, CustomerType customerType, TicketStatus status, DateTimeOffset createdAt)
    {
        Id = id;
        CustomerType = customerType;
        Status = status;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// Calculates how long this ticket has been waiting (if not yet served).
    /// </summary>
    public TimeSpan GetWaitTime() => 
        (CalledAt ?? DateTimeOffset.UtcNow) - CreatedAt;

    public override string ToString() =>
        $"Ticket {Id:N} ({CustomerType}) - {Status}" + 
        (CounterId != null ? $" @ Counter {CounterId}" : "");
}
