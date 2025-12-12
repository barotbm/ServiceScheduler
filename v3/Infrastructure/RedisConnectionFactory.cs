using StackExchange.Redis;

namespace v3.Infrastructure;

/// <summary>
/// Factory for creating and managing Redis connections.
/// Implements singleton pattern for connection reuse.
/// </summary>
public class RedisConnectionFactory
{
    private readonly string _connectionString;
    private readonly ILogger<RedisConnectionFactory> _logger;
    private ConnectionMultiplexer? _connection;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    public RedisConnectionFactory(string connectionString, ILogger<RedisConnectionFactory> logger)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets or creates a Redis connection.
    /// Thread-safe singleton pattern with lazy initialization.
    /// </summary>
    public async Task<ConnectionMultiplexer?> GetConnectionAsync(CancellationToken ct = default)
    {
        // Fast path: connection already established
        if (_connection != null && _connection.IsConnected)
        {
            return _connection;
        }

        // Slow path: need to establish connection
        await _connectionLock.WaitAsync(ct);
        try
        {
            // Double-check: another thread might have created it
            if (_connection != null && _connection.IsConnected)
            {
                return _connection;
            }

            _logger.LogInformation("Attempting to connect to Redis at {ConnectionString}", _connectionString);

            try
            {
                var options = ConfigurationOptions.Parse(_connectionString);
                options.AbortOnConnectFail = false; // Don't throw on initial connect failure
                options.ConnectTimeout = 5000;      // 5 second timeout
                options.SyncTimeout = 5000;

                _connection = await ConnectionMultiplexer.ConnectAsync(options);
                
                _logger.LogInformation("Successfully connected to Redis");
                return _connection;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to Redis at {ConnectionString}", _connectionString);
                return null;
            }
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    /// <summary>
    /// Checks if Redis is currently connected.
    /// </summary>
    public bool IsConnected => _connection?.IsConnected ?? false;

    /// <summary>
    /// Gets the Redis database interface.
    /// </summary>
    public async Task<IDatabase?> GetDatabaseAsync(CancellationToken ct = default)
    {
        var connection = await GetConnectionAsync(ct);
        return connection?.GetDatabase();
    }
}
