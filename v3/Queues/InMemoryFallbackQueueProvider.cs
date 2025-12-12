using v3.Models;

namespace v3.Queues;

/// <summary>
/// In-memory fallback queue provider for when Redis is unavailable.
/// Provides the same interface as RedisQueueProvider but with local state.
/// </summary>
public class InMemoryFallbackQueueProvider : IQueueProvider
{
    private readonly Queue<Ticket> _vipQueue = new();
    private readonly Queue<Ticket> _regularQueue = new();
    private readonly ILogger<InMemoryFallbackQueueProvider> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public InMemoryFallbackQueueProvider(ILogger<InMemoryFallbackQueueProvider> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task EnqueueAsync(Ticket ticket, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        await _lock.WaitAsync(ct);
        try
        {
            switch (ticket.CustomerType)
            {
                case CustomerType.Vip:
                    _vipQueue.Enqueue(ticket);
                    break;
                case CustomerType.Regular:
                    _regularQueue.Enqueue(ticket);
                    break;
                default:
                    throw new ArgumentException($"Unknown customer type: {ticket.CustomerType}");
            }

            _logger.LogDebug("Enqueued {CustomerType} ticket {TicketId} (in-memory)", 
                ticket.CustomerType, ticket.Id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Ticket?> DequeueNextVipAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            return _vipQueue.Count > 0 ? _vipQueue.Dequeue() : null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Ticket?> DequeueNextRegularAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            return _regularQueue.Count > 0 ? _regularQueue.Dequeue() : null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public Task<int> GetVipCountAsync(CancellationToken ct = default)
    {
        return Task.FromResult(_vipQueue.Count);
    }

    public Task<int> GetRegularCountAsync(CancellationToken ct = default)
    {
        return Task.FromResult(_regularQueue.Count);
    }

    public Task<Ticket?> PeekOldestRegularAsync(CancellationToken ct = default)
    {
        var ticket = _regularQueue.Count > 0 ? _regularQueue.Peek() : null;
        return Task.FromResult(ticket);
    }

    public Task<Ticket?> PeekOldestVipAsync(CancellationToken ct = default)
    {
        var ticket = _vipQueue.Count > 0 ? _vipQueue.Peek() : null;
        return Task.FromResult(ticket);
    }
}
