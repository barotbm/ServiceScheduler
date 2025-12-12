using v3.Models;

namespace v3.Persistence;

/// <summary>
/// Repository interface for ticket persistence and analytics.
/// Abstracts the data layer to support different storage backends.
/// </summary>
public interface ITicketRepository
{
    /// <summary>
    /// Saves a new ticket to persistent storage.
    /// </summary>
    Task SaveTicketAsync(Ticket ticket);

    /// <summary>
    /// Updates the status of an existing ticket.
    /// </summary>
    Task UpdateTicketStatusAsync(Guid ticketId, TicketStatus status, DateTimeOffset? timestamp = null);

    /// <summary>
    /// Retrieves a ticket by its ID.
    /// </summary>
    Task<Ticket?> GetTicketByIdAsync(Guid ticketId);

    /// <summary>
    /// Gets historical statistics for reporting and analytics.
    /// </summary>
    Task<TicketStatistics> GetStatisticsAsync();

    /// <summary>
    /// Gets tickets within a date range for reporting.
    /// </summary>
    Task<List<Ticket>> GetTicketsByDateRangeAsync(DateTimeOffset start, DateTimeOffset end);
}

/// <summary>
/// Statistical data computed from historical tickets.
/// </summary>
public record TicketStatistics
{
    public int TotalVipServed { get; init; }
    public int TotalRegularServed { get; init; }
    public TimeSpan AverageVipWait { get; init; }
    public TimeSpan AverageRegularWait { get; init; }
    public double ActualRatio { get; init; }
}
