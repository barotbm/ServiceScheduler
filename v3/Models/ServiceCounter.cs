namespace v3.Models;

public enum CounterStatus
{
    Idle,
    Busy
}

public class ServiceCounter
{
    public string Id { get; init; }
    public CounterStatus Status { get; set; }
    public Guid? CurrentTicketId { get; set; }
    public DateTimeOffset? ServiceStartedAt { get; set; }

    public ServiceCounter(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Counter ID cannot be empty", nameof(id));

        Id = id;
        Status = CounterStatus.Idle;
    }

    public void AssignTicket(Guid ticketId)
    {
        if (Status == CounterStatus.Busy)
            throw new InvalidOperationException($"Counter {Id} is already busy");

        CurrentTicketId = ticketId;
        Status = CounterStatus.Busy;
        ServiceStartedAt = DateTimeOffset.UtcNow;
    }

    public void CompleteService()
    {
        CurrentTicketId = null;
        Status = CounterStatus.Idle;
        ServiceStartedAt = null;
    }
}
