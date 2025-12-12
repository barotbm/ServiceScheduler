using Microsoft.EntityFrameworkCore;
using v3.Models;

namespace v3.Persistence;

/// <summary>
/// Entity Framework Core implementation of ticket repository.
/// Provides persistent storage and analytics queries.
/// </summary>
public class EfTicketRepository : ITicketRepository
{
    private readonly SchedulerDbContext _context;
    private readonly ILogger<EfTicketRepository> _logger;

    public EfTicketRepository(SchedulerDbContext context, ILogger<EfTicketRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task SaveTicketAsync(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        try
        {
            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            _logger.LogDebug("Saved ticket {TicketId} to database", ticket.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save ticket {TicketId}", ticket.Id);
            throw;
        }
    }

    public async Task UpdateTicketStatusAsync(Guid ticketId, TicketStatus status, DateTimeOffset? timestamp = null)
    {
        try
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            
            if (ticket == null)
            {
                _logger.LogWarning("Ticket {TicketId} not found for status update", ticketId);
                return;
            }

            ticket.Status = status;

            // Update appropriate timestamp based on status
            switch (status)
            {
                case TicketStatus.Called:
                    ticket.CalledAt = timestamp ?? DateTimeOffset.UtcNow;
                    break;
                case TicketStatus.Served:
                    ticket.ServedAt = timestamp ?? DateTimeOffset.UtcNow;
                    break;
            }

            await _context.SaveChangesAsync();

            _logger.LogDebug("Updated ticket {TicketId} status to {Status}", ticketId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update ticket {TicketId} status", ticketId);
            throw;
        }
    }

    public async Task<Ticket?> GetTicketByIdAsync(Guid ticketId)
    {
        try
        {
            return await _context.Tickets.FindAsync(ticketId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get ticket {TicketId}", ticketId);
            throw;
        }
    }

    public async Task<TicketStatistics> GetStatisticsAsync()
    {
        try
        {
            var servedTickets = await _context.Tickets
                .Where(t => t.Status == TicketStatus.Served)
                .ToListAsync();

            var vipServed = servedTickets.Where(t => t.CustomerType == CustomerType.Vip).ToList();
            var regularServed = servedTickets.Where(t => t.CustomerType == CustomerType.Regular).ToList();

            var avgVipWait = vipServed.Count > 0
                ? TimeSpan.FromTicks((long)vipServed.Average(t => t.GetWaitTime().Ticks))
                : TimeSpan.Zero;

            var avgRegularWait = regularServed.Count > 0
                ? TimeSpan.FromTicks((long)regularServed.Average(t => t.GetWaitTime().Ticks))
                : TimeSpan.Zero;

            var actualRatio = regularServed.Count > 0
                ? (double)vipServed.Count / regularServed.Count
                : 0;

            return new TicketStatistics
            {
                TotalVipServed = vipServed.Count,
                TotalRegularServed = regularServed.Count,
                AverageVipWait = avgVipWait,
                AverageRegularWait = avgRegularWait,
                ActualRatio = actualRatio
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to compute statistics");
            throw;
        }
    }

    public async Task<List<Ticket>> GetTicketsByDateRangeAsync(DateTimeOffset start, DateTimeOffset end)
    {
        try
        {
            return await _context.Tickets
                .Where(t => t.CreatedAt >= start && t.CreatedAt <= end)
                .OrderBy(t => t.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get tickets by date range");
            throw;
        }
    }
}
