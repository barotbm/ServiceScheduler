namespace v3.Models;

/// <summary>
/// Represents the type of customer in the system.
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
    Waiting,
    Called,
    Served,
    NoShow
}

/// <summary>
/// Represents a service ticket for a customer.
/// Production-ready model with full tracking capabilities.
/// </summary>
public class Ticket
{
    public Guid Id { get; init; }
    public CustomerType CustomerType { get; init; }
    public TicketStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CalledAt { get; set; }
    public DateTimeOffset? ServedAt { get; set; }
    public string? CounterId { get; set; }

    public Ticket(CustomerType customerType)
    {
        Id = Guid.NewGuid();
        CustomerType = customerType;
        Status = TicketStatus.Waiting;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    // Constructor for deserialization and testing
    public Ticket(Guid id, CustomerType customerType, TicketStatus status, DateTimeOffset createdAt)
    {
        Id = id;
        CustomerType = customerType;
        Status = status;
        CreatedAt = createdAt;
    }

    // Parameterless constructor for EF Core
    public Ticket()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public TimeSpan GetWaitTime() => 
        (CalledAt ?? DateTimeOffset.UtcNow) - CreatedAt;

    public override string ToString() =>
        $"Ticket {Id:N} ({CustomerType}) - {Status}" + 
        (CounterId != null ? $" @ {CounterId}" : "");
}
