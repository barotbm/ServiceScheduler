using v3.Persistence;
using Microsoft.EntityFrameworkCore;

namespace v3.Infrastructure;

/// <summary>
/// Health check services for monitoring system dependencies.
/// Provides methods to verify Redis, database, and overall system health.
/// </summary>
public class HealthCheckService
{
    private readonly RedisConnectionFactory _redisFactory;
    private readonly SchedulerDbContext _dbContext;
    private readonly ILogger<HealthCheckService> _logger;

    public HealthCheckService(
        RedisConnectionFactory redisFactory,
        SchedulerDbContext dbContext,
        ILogger<HealthCheckService> logger)
    {
        _redisFactory = redisFactory ?? throw new ArgumentNullException(nameof(redisFactory));
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Checks if Redis is accessible and responding.
    /// </summary>
    public async Task<HealthCheckResult> CheckRedisAsync(CancellationToken ct = default)
    {
        try
        {
            var connection = await _redisFactory.GetConnectionAsync(ct);
            
            if (connection == null || !connection.IsConnected)
            {
                _logger.LogHealthCheck("Redis", false, "Not connected");
                return new HealthCheckResult
                {
                    Healthy = false,
                    Component = "Redis",
                    Message = "Redis connection not available"
                };
            }

            // Try a simple ping
            var db = connection.GetDatabase();
            var pingTime = await db.PingAsync();

            _logger.LogHealthCheck("Redis", true, $"Ping: {pingTime.TotalMilliseconds}ms");

            return new HealthCheckResult
            {
                Healthy = true,
                Component = "Redis",
                Message = $"Connected (ping: {pingTime.TotalMilliseconds:F1}ms)",
                ResponseTimeMs = pingTime.TotalMilliseconds
            };
        }
        catch (Exception ex)
        {
            _logger.LogHealthCheck("Redis", false, ex.Message);
            
            return new HealthCheckResult
            {
                Healthy = false,
                Component = "Redis",
                Message = $"Error: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Checks if the database is accessible and responsive.
    /// </summary>
    public async Task<HealthCheckResult> CheckDatabaseAsync(CancellationToken ct = default)
    {
        try
        {
            var startTime = DateTimeOffset.UtcNow;
            
            // Simple query to test connectivity
            var canConnect = await _dbContext.Database.CanConnectAsync(ct);
            
            var duration = DateTimeOffset.UtcNow - startTime;

            if (!canConnect)
            {
                _logger.LogHealthCheck("Database", false, "Cannot connect");
                
                return new HealthCheckResult
                {
                    Healthy = false,
                    Component = "Database",
                    Message = "Cannot connect to database"
                };
            }

            _logger.LogHealthCheck("Database", true, $"Response: {duration.TotalMilliseconds}ms");

            return new HealthCheckResult
            {
                Healthy = true,
                Component = "Database",
                Message = $"Connected (response: {duration.TotalMilliseconds:F1}ms)",
                ResponseTimeMs = duration.TotalMilliseconds
            };
        }
        catch (Exception ex)
        {
            _logger.LogHealthCheck("Database", false, ex.Message);
            
            return new HealthCheckResult
            {
                Healthy = false,
                Component = "Database",
                Message = $"Error: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Performs a comprehensive health check of all system components.
    /// </summary>
    public async Task<SystemHealthResult> CheckSystemHealthAsync(CancellationToken ct = default)
    {
        var redisHealth = await CheckRedisAsync(ct);
        var dbHealth = await CheckDatabaseAsync(ct);

        var overallHealthy = redisHealth.Healthy && dbHealth.Healthy;

        _logger.LogInformation(
            "System health check: Overall={Overall}, Redis={Redis}, Database={Database}",
            overallHealthy ? "Healthy" : "Degraded",
            redisHealth.Healthy,
            dbHealth.Healthy);

        return new SystemHealthResult
        {
            Healthy = overallHealthy,
            Redis = redisHealth,
            Database = dbHealth,
            Timestamp = DateTimeOffset.UtcNow
        };
    }
}

/// <summary>
/// Result of a health check for a specific component.
/// </summary>
public record HealthCheckResult
{
    public bool Healthy { get; init; }
    public string Component { get; init; } = "";
    public string Message { get; init; } = "";
    public double? ResponseTimeMs { get; init; }
}

/// <summary>
/// Comprehensive system health status.
/// </summary>
public record SystemHealthResult
{
    public bool Healthy { get; init; }
    public HealthCheckResult Redis { get; init; } = null!;
    public HealthCheckResult Database { get; init; } = null!;
    public DateTimeOffset Timestamp { get; init; }
}
