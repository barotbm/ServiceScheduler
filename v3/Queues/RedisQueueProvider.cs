using System.Text.Json;
using StackExchange.Redis;
using v3.Infrastructure;
using v3.Models;

namespace v3.Queues;

/// <summary>
/// Redis-backed queue provider for distributed, scalable queue management.
/// 
/// Implementation Details:
/// - Uses Redis Lists for FIFO queue operations (LPUSH for enqueue, RPOP for dequeue)
/// - Stores ticket data as JSON in Redis Hashes keyed by ticket ID
/// - Provides atomic operations to prevent race conditions
/// - Gracefully handles Redis disconnections
/// 
/// Redis Keys:
/// - scheduler:queue:vip - List of VIP ticket IDs
/// - scheduler:queue:regular - List of Regular ticket IDs
/// - scheduler:ticket:{id} - Hash containing ticket data
/// </summary>
public class RedisQueueProvider : IQueueProvider
{
    private readonly RedisConnectionFactory _connectionFactory;
    private readonly ILogger<RedisQueueProvider> _logger;

    private const string VipQueueKey = "scheduler:queue:vip";
    private const string RegularQueueKey = "scheduler:queue:regular";
    private const string TicketKeyPrefix = "scheduler:ticket:";

    public RedisQueueProvider(
        RedisConnectionFactory connectionFactory,
        ILogger<RedisQueueProvider> logger)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task EnqueueAsync(Ticket ticket, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        var db = await _connectionFactory.GetDatabaseAsync(ct);
        if (db == null)
        {
            throw new InvalidOperationException("Redis connection not available");
        }

        try
        {
            // Store ticket data
            var ticketKey = GetTicketKey(ticket.Id);
            var ticketJson = JsonSerializer.Serialize(ticket);
            await db.StringSetAsync(ticketKey, ticketJson);

            // Add to appropriate queue (LPUSH adds to left/head, RPOP removes from right/tail = FIFO)
            var queueKey = ticket.CustomerType == CustomerType.Vip ? VipQueueKey : RegularQueueKey;
            await db.ListLeftPushAsync(queueKey, ticket.Id.ToString());

            _logger.LogDebug("Enqueued {CustomerType} ticket {TicketId}", ticket.CustomerType, ticket.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enqueue ticket {TicketId}", ticket.Id);
            throw;
        }
    }

    public async Task<Ticket?> DequeueNextVipAsync(CancellationToken ct = default)
    {
        return await DequeueFromQueueAsync(VipQueueKey, ct);
    }

    public async Task<Ticket?> DequeueNextRegularAsync(CancellationToken ct = default)
    {
        return await DequeueFromQueueAsync(RegularQueueKey, ct);
    }

    public async Task<int> GetVipCountAsync(CancellationToken ct = default)
    {
        return await GetQueueCountAsync(VipQueueKey, ct);
    }

    public async Task<int> GetRegularCountAsync(CancellationToken ct = default)
    {
        return await GetQueueCountAsync(RegularQueueKey, ct);
    }

    public async Task<Ticket?> PeekOldestRegularAsync(CancellationToken ct = default)
    {
        return await PeekFromQueueAsync(RegularQueueKey, ct);
    }

    public async Task<Ticket?> PeekOldestVipAsync(CancellationToken ct = default)
    {
        return await PeekFromQueueAsync(VipQueueKey, ct);
    }

    private async Task<Ticket?> DequeueFromQueueAsync(string queueKey, CancellationToken ct)
    {
        var db = await _connectionFactory.GetDatabaseAsync(ct);
        if (db == null)
        {
            throw new InvalidOperationException("Redis connection not available");
        }

        try
        {
            // RPOP removes from right/tail (oldest in FIFO)
            var ticketIdValue = await db.ListRightPopAsync(queueKey);
            
            if (ticketIdValue.IsNullOrEmpty)
            {
                return null;
            }

            var ticketId = Guid.Parse(ticketIdValue.ToString());
            var ticket = await GetTicketByIdAsync(ticketId, ct);

            if (ticket == null)
            {
                _logger.LogWarning("Ticket {TicketId} was in queue but data not found", ticketId);
            }

            return ticket;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to dequeue from {QueueKey}", queueKey);
            throw;
        }
    }

    private async Task<Ticket?> PeekFromQueueAsync(string queueKey, CancellationToken ct)
    {
        var db = await _connectionFactory.GetDatabaseAsync(ct);
        if (db == null)
        {
            throw new InvalidOperationException("Redis connection not available");
        }

        try
        {
            // LINDEX -1 gets the rightmost (oldest) element without removing it
            var ticketIdValue = await db.ListGetByIndexAsync(queueKey, -1);
            
            if (ticketIdValue.IsNullOrEmpty)
            {
                return null;
            }

            var ticketId = Guid.Parse(ticketIdValue.ToString());
            return await GetTicketByIdAsync(ticketId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to peek from {QueueKey}", queueKey);
            throw;
        }
    }

    private async Task<int> GetQueueCountAsync(string queueKey, CancellationToken ct)
    {
        var db = await _connectionFactory.GetDatabaseAsync(ct);
        if (db == null)
        {
            throw new InvalidOperationException("Redis connection not available");
        }

        try
        {
            var length = await db.ListLengthAsync(queueKey);
            return (int)length;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get count for {QueueKey}", queueKey);
            throw;
        }
    }

    private async Task<Ticket?> GetTicketByIdAsync(Guid ticketId, CancellationToken ct)
    {
        var db = await _connectionFactory.GetDatabaseAsync(ct);
        if (db == null)
        {
            return null;
        }

        var ticketKey = GetTicketKey(ticketId);
        var ticketJson = await db.StringGetAsync(ticketKey);

        if (ticketJson.IsNullOrEmpty)
        {
            return null;
        }

        return JsonSerializer.Deserialize<Ticket>(ticketJson.ToString());
    }

    private static string GetTicketKey(Guid ticketId) => $"{TicketKeyPrefix}{ticketId}";
}
