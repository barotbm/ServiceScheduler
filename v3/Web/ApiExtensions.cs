using v3.Models;
using v3.Scheduling;

namespace v3.Web;

/// <summary>
/// Extension methods for mapping scheduler API endpoints.
/// Provides a clean, organized way to define all HTTP routes.
/// </summary>
public static class ApiExtensions
{
    /// <summary>
    /// Maps all scheduler-related API endpoints.
    /// </summary>
    public static IEndpointRouteBuilder MapSchedulerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/scheduler")
            .WithTags("Scheduler")
            .WithOpenApi();

        // POST /api/scheduler/tickets - Create a new ticket
        group.MapPost("/tickets", async (
            CustomerTypeRequest request,
            IScheduler scheduler,
            CancellationToken ct) =>
        {
            var ticket = await scheduler.AddTicketAsync(request.CustomerType, ct);
            
            return Results.Created($"/api/scheduler/tickets/{ticket.Id}", new TicketResponse
            {
                Id = ticket.Id,
                CustomerType = ticket.CustomerType,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                Position = await GetApproximatePosition(scheduler, ticket, ct)
            });
        })
        .WithName("CreateTicket")
        .WithSummary("Create a new service ticket")
        .WithDescription("Adds a new customer (VIP or Regular) to the queue");

        // POST /api/scheduler/next-customer - Get next customer to serve
        group.MapPost("/next-customer", async (
            string counterId,
            IScheduler scheduler,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(counterId))
            {
                return Results.BadRequest(new { error = "counterId is required" });
            }

            var ticket = await scheduler.GetNextTicketAsync(counterId, ct);

            if (ticket == null)
            {
                return Results.NotFound(new { message = "No customers waiting in queue" });
            }

            return Results.Ok(new TicketResponse
            {
                Id = ticket.Id,
                CustomerType = ticket.CustomerType,
                Status = ticket.Status,
                CreatedAt = ticket.CreatedAt,
                CalledAt = ticket.CalledAt,
                CounterId = ticket.CounterId,
                WaitTimeSeconds = ticket.GetWaitTime().TotalSeconds
            });
        })
        .WithName("GetNextCustomer")
        .WithSummary("Get the next customer to serve")
        .WithDescription("Retrieves the next ticket according to scheduling rules (2:1 VIP:Regular ratio with fairness)");

        // POST /api/scheduler/tickets/{id}/served - Mark ticket as served
        group.MapPost("/tickets/{id}/served", async (
            Guid id,
            ServeRequest request,
            IScheduler scheduler,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.CounterId))
            {
                return Results.BadRequest(new { error = "counterId is required" });
            }

            try
            {
                await scheduler.MarkServedAsync(id, request.CounterId, ct);
                return Results.Ok(new { message = "Ticket marked as served", ticketId = id });
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        })
        .WithName("MarkTicketServed")
        .WithSummary("Mark a ticket as served")
        .WithDescription("Updates ticket status to indicate service is complete");

        // GET /api/scheduler/stats - Get queue statistics
        group.MapGet("/stats", async (IScheduler scheduler, CancellationToken ct) =>
        {
            var stats = await scheduler.GetStatsAsync(ct);
            
            return Results.Ok(new StatsResponse
            {
                TotalServed = stats.TotalServed,
                VipServed = stats.TotalVipServed,
                RegularServed = stats.TotalRegularServed,
                CurrentVipQueue = stats.CurrentVipQueueSize,
                CurrentRegularQueue = stats.CurrentRegularQueueSize,
                AverageVipWaitSeconds = stats.AverageVipWait.TotalSeconds,
                AverageRegularWaitSeconds = stats.AverageRegularWait.TotalSeconds,
                ActualRatio = stats.ActualRatio,
                MaxWaitOverrides = stats.MaxWaitOverrides
            });
        })
        .WithName("GetStatistics")
        .WithSummary("Get queue statistics")
        .WithDescription("Returns comprehensive statistics about queue performance and current state");

        return app;
    }

    private static async Task<int> GetApproximatePosition(
        IScheduler scheduler, 
        Ticket ticket, 
        CancellationToken ct)
    {
        var stats = await scheduler.GetStatsAsync(ct);
        return ticket.CustomerType == CustomerType.Vip 
            ? stats.CurrentVipQueueSize 
            : stats.CurrentRegularQueueSize;
    }
}

// Request/Response DTOs

public record CustomerTypeRequest
{
    public CustomerType CustomerType { get; init; }
}

public record ServeRequest
{
    public string CounterId { get; init; } = "";
}

public record TicketResponse
{
    public Guid Id { get; init; }
    public CustomerType CustomerType { get; init; }
    public TicketStatus Status { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CalledAt { get; init; }
    public DateTimeOffset? ServedAt { get; init; }
    public string? CounterId { get; init; }
    public double? WaitTimeSeconds { get; init; }
    public int? Position { get; init; }
}

public record StatsResponse
{
    public int TotalServed { get; init; }
    public int VipServed { get; init; }
    public int RegularServed { get; init; }
    public int CurrentVipQueue { get; init; }
    public int CurrentRegularQueue { get; init; }
    public double AverageVipWaitSeconds { get; init; }
    public double AverageRegularWaitSeconds { get; init; }
    public double ActualRatio { get; init; }
    public int MaxWaitOverrides { get; init; }
}
