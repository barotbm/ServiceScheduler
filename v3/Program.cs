using Microsoft.EntityFrameworkCore;
using v3.Config;
using v3.Infrastructure;
using v3.Observability;
using v3.Persistence;
using v3.Queues;
using v3.Scheduling;
using v3.Web;

namespace v3;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure logging
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.AddDebug();

        // Load configuration
        var schedulerConfig = new SchedulerConfig();
        builder.Configuration.GetSection("SchedulerConfig").Bind(schedulerConfig);
        schedulerConfig.Validate();

        var redisConfig = new RedisConfig();
        builder.Configuration.GetSection("Redis").Bind(redisConfig);
        redisConfig.Validate();

        // Register configuration
        builder.Services.AddSingleton(schedulerConfig);
        builder.Services.AddSingleton(redisConfig);

        // Register infrastructure services
        builder.Services.AddSingleton<RedisConnectionFactory>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<RedisConnectionFactory>>();
            return new RedisConnectionFactory(redisConfig.ConnectionString, logger);
        });

        builder.Services.AddSingleton<MetricsRecorder>();
        builder.Services.AddScoped<HealthCheckService>();

        // Register database
        builder.Services.AddDbContext<SchedulerDbContext>(options =>
        {
            var connectionString = builder.Configuration.GetConnectionString("SchedulerDb");
            options.UseSqlite(connectionString);
        });

        // Register repository
        builder.Services.AddScoped<ITicketRepository, EfTicketRepository>();

        // Register queue provider with fallback logic
        builder.Services.AddSingleton<IQueueProvider>(sp =>
        {
            var redisFactory = sp.GetRequiredService<RedisConnectionFactory>();
            var logger = sp.GetRequiredService<ILogger<RedisQueueProvider>>();
            var fallbackLogger = sp.GetRequiredService<ILogger<InMemoryFallbackQueueProvider>>();

            // Try to connect to Redis
            var connection = redisFactory.GetConnectionAsync().GetAwaiter().GetResult();

            if (connection != null && connection.IsConnected)
            {
                logger.LogInformation("Using Redis queue provider");
                return new RedisQueueProvider(redisFactory, logger);
            }
            else if (redisConfig.EnableFallback)
            {
                fallbackLogger.LogWarning("Redis unavailable, using in-memory fallback queue provider");
                return new InMemoryFallbackQueueProvider(fallbackLogger);
            }
            else
            {
                throw new InvalidOperationException("Redis unavailable and fallback is disabled");
            }
        });

        // Register scheduler
        builder.Services.AddSingleton<IScheduler, RedisBackedScheduler>();

        // Add API documentation
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new()
            {
                Title = "Service Scheduler API",
                Version = "v3",
                Description = "Production-ready service scheduler with 2:1 VIP:Regular ratio and fairness guarantees"
            });
        });

        // Add CORS (for development/demo purposes)
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        var app = builder.Build();

        // Ensure database is created
        using (var scope = app.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SchedulerDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
            app.Logger.LogInformation("Database initialized");
        }

        // Configure middleware
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
            app.Logger.LogInformation("Swagger UI available at /swagger");
        }

        app.UseCors();

        // Map health check endpoints
        app.MapGet("/health", async (HealthCheckService healthCheck, CancellationToken ct) =>
        {
            var result = await healthCheck.CheckSystemHealthAsync(ct);
            return result.Healthy ? Results.Ok(result) : Results.StatusCode(503);
        })
        .WithName("HealthCheck")
        .WithTags("Health")
        .WithSummary("System health check")
        .WithDescription("Checks Redis, database, and overall system health");

        app.MapGet("/health/redis", async (HealthCheckService healthCheck, CancellationToken ct) =>
        {
            var result = await healthCheck.CheckRedisAsync(ct);
            return result.Healthy ? Results.Ok(result) : Results.StatusCode(503);
        })
        .WithName("RedisHealthCheck")
        .WithTags("Health")
        .WithSummary("Redis health check");

        app.MapGet("/health/db", async (HealthCheckService healthCheck, CancellationToken ct) =>
        {
            var result = await healthCheck.CheckDatabaseAsync(ct);
            return result.Healthy ? Results.Ok(result) : Results.StatusCode(503);
        })
        .WithName("DatabaseHealthCheck")
        .WithTags("Health")
        .WithSummary("Database health check");

        // Map scheduler API endpoints
        app.MapSchedulerEndpoints();

        // Root endpoint with API information
        app.MapGet("/", () => Results.Ok(new
        {
            service = "Service Scheduler API",
            version = "3.0",
            description = "Production-ready scheduler with Redis backing and fairness guarantees",
            endpoints = new
            {
                swagger = "/swagger",
                health = "/health",
                api = "/api/scheduler"
            },
            config = new
            {
                ratio = schedulerConfig.GetRatioDescription(),
                maxWait = $"{schedulerConfig.MaxRegularWaitMinutes} minutes",
                redis = redisConfig.EnableFallback ? "Enabled with fallback" : "Enabled"
            }
        }))
        .ExcludeFromDescription();

        app.Logger.LogInformation(
            "Service Scheduler v3 starting - Config: {Config}, Redis: {Redis}",
            schedulerConfig,
            redisConfig.ConnectionString);

        await app.RunAsync();
    }
}
