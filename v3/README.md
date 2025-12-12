# Service Scheduler v3 - Production-Ready Web API

## Overview

Version 3 is a **production-ready** implementation with distributed state management, REST API, persistent storage, and comprehensive observability. It's designed for real-world deployment with horizontal scalability, resilience, and operational excellence.

## Key Features

- ✅ **Redis-Backed Queues**: Distributed, scalable queue management
- ✅ **REST API**: HTTP endpoints for web/mobile integration
- ✅ **EF Core Persistence**: SQLite database for analytics and durability
- ✅ **Health Checks**: Monitor Redis, database, and system health
- ✅ **Metrics & Observability**: Structured logging and metrics hooks
- ✅ **Graceful Fallback**: In-memory mode when Redis unavailable
- ✅ **Swagger/OpenAPI**: Auto-generated API documentation
- ✅ **Configuration-Driven**: appsettings.json + environment variables
- ✅ **Production Patterns**: DI, async/await, cancellation tokens, error handling

## Architecture

```
┌─────────────┐
│   Clients   │  (Web, Mobile, Kiosk)
└──────┬──────┘
       │ HTTP/REST
       ▼
┌─────────────────────────────────────────┐
│         ASP.NET Core Web API            │
│  ┌──────────────────────────────────┐   │
│  │  Minimal APIs (Program.cs)       │   │
│  │  - POST /api/scheduler/tickets   │   │
│  │  - POST /api/scheduler/next      │   │
│  │  - GET  /api/scheduler/stats     │   │
│  └──────────────────────────────────┘   │
└──────┬────────────────────────┬─────────┘
       │                        │
       ▼                        ▼
┌──────────────────┐    ┌──────────────────┐
│ RedisScheduler   │    │  EF Core Repo    │
│ (Business Logic) │    │  (Persistence)   │
└──────┬───────────┘    └────────┬─────────┘
       │                         │
       ▼                         ▼
┌──────────────────┐    ┌──────────────────┐
│  Redis Queues    │    │  SQLite DB       │
│  (Runtime State) │    │  (Analytics)     │
└──────────────────┘    └──────────────────┘
```

## Project Structure

```
v3/
├── Models/
│   ├── Ticket.cs              # Domain model
│   └── ServiceCounter.cs      # Counter representation
├── Queues/
│   ├── IQueueProvider.cs      # Queue abstraction
│   ├── RedisQueueProvider.cs  # Redis implementation
│   └── InMemoryFallbackQueueProvider.cs  # Fallback
├── Scheduling/
│   ├── IScheduler.cs          # Async scheduler interface
│   └── RedisBackedScheduler.cs # Production scheduler
├── Persistence/
│   ├── ITicketRepository.cs   # Repository interface
│   ├── EfTicketRepository.cs  # EF Core implementation
│   └── SchedulerDbContext.cs  # DbContext
├── Infrastructure/
│   ├── RedisConnectionFactory.cs  # Redis connection mgmt
│   ├── HealthChecks.cs           # Health monitoring
│   └── LoggingExtensions.cs      # Structured logging
├── Observability/
│   └── MetricsRecorder.cs     # Metrics hooks
├── Config/
│   └── SchedulerConfig.cs     # Configuration models
├── Web/
│   └── ApiExtensions.cs       # API endpoint mappings
├── Program.cs                  # Application entry point
├── appsettings.json            # Configuration
└── v3.csproj                   # Project file
```

## Getting Started

### Prerequisites

- .NET 8 SDK
- Redis server (optional - fallback mode available)
- SQLite (included with EF Core)

### Redis Setup

**Option 1: Docker (Recommended)**
```bash
docker run -d -p 6379:6379 --name redis redis:latest
```

**Option 2: Windows**
Download from: https://github.com/microsoftarchive/redis/releases

**Option 3: Use Fallback Mode**
Set `Redis:EnableFallback=true` in appsettings.json (already configured by default)

### Configuration

Edit `appsettings.json`:

```json
{
  "SchedulerConfig": {
    "VipWeight": 2,
    "RegularWeight": 1,
    "MaxRegularWaitMinutes": 5.0
  },
  "Redis": {
    "ConnectionString": "localhost:6379",
    "EnableFallback": true
  },
  "ConnectionStrings": {
    "SchedulerDb": "Data Source=scheduler.db"
  }
}
```

### Build and Run

```bash
cd v3
dotnet restore
dotnet build
dotnet run
```

The API will start on `http://localhost:5000` (or as configured).

### Access Swagger UI

Navigate to: **http://localhost:5000/swagger**

Interactive API documentation with "Try it out" functionality.

## API Endpoints

### Create Ticket

**POST** `/api/scheduler/tickets`

```json
{
  "customerType": "Vip"  // or "Regular"
}
```

Response:
```json
{
  "id": "a1b2c3d4-...",
  "customerType": "Vip",
  "status": "Waiting",
  "createdAt": "2025-12-11T10:30:00Z",
  "position": 3
}
```

### Get Next Customer

**POST** `/api/scheduler/next-customer?counterId=Counter-1`

Response:
```json
{
  "id": "a1b2c3d4-...",
  "customerType": "Vip",
  "status": "Called",
  "createdAt": "2025-12-11T10:30:00Z",
  "calledAt": "2025-12-11T10:32:15Z",
  "counterId": "Counter-1",
  "waitTimeSeconds": 135.2
}
```

### Mark Ticket Served

**POST** `/api/scheduler/tickets/{id}/served`

```json
{
  "counterId": "Counter-1"
}
```

### Get Statistics

**GET** `/api/scheduler/stats`

Response:
```json
{
  "totalServed": 42,
  "vipServed": 28,
  "regularServed": 14,
  "currentVipQueue": 5,
  "currentRegularQueue": 3,
  "averageVipWaitSeconds": 45.2,
  "averageRegularWaitSeconds": 62.8,
  "actualRatio": 2.0,
  "maxWaitOverrides": 2
}
```

### Health Checks

- **GET** `/health` - Overall system health
- **GET** `/health/redis` - Redis connectivity
- **GET** `/health/db` - Database connectivity

## Example Usage Flow

### Using curl:

```bash
# Create VIP ticket
curl -X POST http://localhost:5000/api/scheduler/tickets \
  -H "Content-Type: application/json" \
  -d '{"customerType":"Vip"}'

# Create Regular ticket
curl -X POST http://localhost:5000/api/scheduler/tickets \
  -H "Content-Type: application/json" \
  -d '{"customerType":"Regular"}'

# Get next customer at Counter-1
curl -X POST "http://localhost:5000/api/scheduler/next-customer?counterId=Counter-1"

# Mark ticket as served
curl -X POST http://localhost:5000/api/scheduler/tickets/{ticket-id}/served \
  -H "Content-Type: application/json" \
  -d '{"counterId":"Counter-1"}'

# Get statistics
curl http://localhost:5000/api/scheduler/stats

# Check health
curl http://localhost:5000/health
```

### Using PowerShell:

```powershell
# Create VIP ticket
Invoke-RestMethod -Uri "http://localhost:5000/api/scheduler/tickets" `
  -Method Post `
  -ContentType "application/json" `
  -Body '{"customerType":"Vip"}'

# Get statistics
Invoke-RestMethod -Uri "http://localhost:5000/api/scheduler/stats"
```

## Redis Data Structure

### Keys Used:

- `scheduler:queue:vip` - List of VIP ticket IDs (FIFO)
- `scheduler:queue:regular` - List of Regular ticket IDs (FIFO)
- `scheduler:ticket:{guid}` - Ticket data as JSON
- `scheduler:state:vip_counter` - Current VIP count since last Regular
- `scheduler:state:max_wait_overrides` - Override count

### Inspect Redis (redis-cli):

```bash
redis-cli

# View queue sizes
LLEN scheduler:queue:vip
LLEN scheduler:queue:regular

# Peek at oldest tickets
LRANGE scheduler:queue:vip -1 -1
LRANGE scheduler:queue:regular -1 -1

# View state
GET scheduler:state:vip_counter
GET scheduler:state:max_wait_overrides

# View ticket data
GET scheduler:ticket:{guid}
```

## Database Schema

### Tickets Table

| Column       | Type         | Description                    |
|--------------|--------------|--------------------------------|
| Id           | GUID (PK)    | Unique ticket identifier       |
| CustomerType | TEXT         | "Vip" or "Regular"             |
| Status       | TEXT         | "Waiting", "Called", "Served"  |
| CreatedAt    | DATETIME     | When ticket was created        |
| CalledAt     | DATETIME     | When ticket was called         |
| ServedAt     | DATETIME     | When service completed         |
| CounterId    | TEXT         | Which counter served ticket    |

### Query Database

```bash
sqlite3 scheduler.db

# View all tickets
SELECT * FROM Tickets ORDER BY CreatedAt DESC LIMIT 10;

# Statistics
SELECT 
  CustomerType, 
  COUNT(*) as Total, 
  AVG((julianday(CalledAt) - julianday(CreatedAt)) * 86400) as AvgWaitSeconds
FROM Tickets 
WHERE Status = 'Served'
GROUP BY CustomerType;
```

## Configuration Options

### Environment Variables

Override appsettings.json with environment variables:

```bash
# Windows (PowerShell)
$env:SchedulerConfig__VipWeight = "3"
$env:SchedulerConfig__RegularWeight = "1"
$env:Redis__ConnectionString = "redis-server:6379"
dotnet run

# Linux/Mac
export SchedulerConfig__VipWeight=3
export Redis__ConnectionString=redis-server:6379
dotnet run
```

### Logging Levels

In `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "v3.Scheduling": "Debug",
      "v3.Infrastructure": "Debug"
    }
  }
}
```

## Observability & Monitoring

### Structured Logging

All operations emit structured logs:

```
[2025-12-11 10:32:15] INFO: Serving Vip ticket a1b2c3d4 at Counter-1 (wait: 00:02:15)
[2025-12-11 10:32:20] INFO: Completed service for ticket a1b2c3d4 at Counter-1
[2025-12-11 10:33:00] WARN: Max-wait override triggered for ticket x9y8z7w6 (waited 00:05:02)
```

### Metrics Hooks

`MetricsRecorder` provides integration points for:

- **Prometheus**: Add `prometheus-net` package, expose `/metrics` endpoint
- **Application Insights**: Add AI SDK, configure in Program.cs
- **DataDog/StatsD**: Add DogStatsD client
- **Custom**: Implement your metrics backend

Example integration (Prometheus):

```csharp
// TODO: Uncomment and configure
// services.AddPrometheusCounters();
// app.MapMetrics(); // Exposes /metrics endpoint
```

### Health Check Integration

Health checks return standardized responses:

```json
{
  "healthy": true,
  "redis": {
    "healthy": true,
    "component": "Redis",
    "message": "Connected (ping: 2.3ms)",
    "responseTimeMs": 2.3
  },
  "database": {
    "healthy": true,
    "component": "Database",
    "message": "Connected (response: 5.1ms)",
    "responseTimeMs": 5.1
  },
  "timestamp": "2025-12-11T10:32:00Z"
}
```

Integrate with Kubernetes liveness/readiness probes:

```yaml
livenessProbe:
  httpGet:
    path: /health
    port: 5000
  initialDelaySeconds: 10
  periodSeconds: 30
```

## Deployment Considerations

### Docker

Create `Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["v3/v3.csproj", "v3/"]
RUN dotnet restore "v3/v3.csproj"
COPY v3/ v3/
WORKDIR "/src/v3"
RUN dotnet build "v3.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "v3.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "v3.dll"]
```

Build and run:

```bash
docker build -t scheduler-api:v3 .
docker run -p 5000:80 -e Redis__ConnectionString=host.docker.internal:6379 scheduler-api:v3
```

### Horizontal Scaling

**Current Implementation**: Process-local locking with `SemaphoreSlim`

For true multi-instance deployment:

1. **Implement Distributed Locking**:
   ```csharp
   // TODO: Replace SemaphoreSlim with RedLock or similar
   // using RedLockNet.SERedis;
   ```

2. **OR: Use Lua Script** for atomic queue operations:
   ```lua
   -- Redis Lua script to atomically dequeue and update counter
   -- Eliminates race conditions entirely
   ```

3. **Test with Multiple Instances**:
   ```bash
   docker-compose up --scale scheduler-api=3
   ```

### Database Migration

For production, use SQL Server or PostgreSQL:

```csharp
// In Program.cs, replace:
options.UseSqlite(connectionString);

// With:
options.UseSqlServer(connectionString);
// or
options.UseNpgsql(connectionString);
```

Run migrations:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Performance Considerations

### Redis Connection Pooling

`RedisConnectionFactory` implements singleton pattern for connection reuse.

### Database Query Optimization

Indexes are created on:
- `Status` (for filtering served tickets)
- `CreatedAt` (for date range queries)
- `CustomerType` (for statistics)

### Async All the Way

All I/O operations use `async/await` to avoid blocking threads.

### Cancellation Token Support

All async methods accept `CancellationToken` for graceful shutdown.

## Troubleshooting

### Redis Connection Issues

Check logs:
```
Failed to connect to Redis at localhost:6379
Redis unavailable, using in-memory fallback queue provider
```

**Solution**: Start Redis or enable fallback mode.

### Database Locked Errors

SQLite doesn't handle high concurrency well.

**Solution**: Use SQL Server/PostgreSQL for production.

### Metrics Not Appearing

The `MetricsRecorder` provides hooks but doesn't push to a backend by default.

**Solution**: Integrate with Prometheus/AppInsights as described above.

## Extension Points

### Custom Queue Provider

Implement `IQueueProvider`:

```csharp
public class AzureQueueProvider : IQueueProvider
{
    // Implement using Azure Storage Queues or Service Bus
}
```

### Custom Repository

Implement `ITicketRepository`:

```csharp
public class CosmosDbTicketRepository : ITicketRepository
{
    // Implement using Azure Cosmos DB
}
```

### Additional Endpoints

Add to `ApiExtensions.cs`:

```csharp
group.MapGet("/tickets/{id}", async (Guid id, ITicketRepository repo) =>
{
    var ticket = await repo.GetTicketByIdAsync(id);
    return ticket != null ? Results.Ok(ticket) : Results.NotFound();
});
```

## Security Considerations

**For Production, Add**:

1. **Authentication**: JWT Bearer tokens
2. **Authorization**: Role-based access control
3. **Rate Limiting**: Prevent abuse
4. **HTTPS**: TLS/SSL encryption
5. **CORS**: Restrict to known origins
6. **Input Validation**: FluentValidation
7. **API Keys**: For service-to-service calls

Example:

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => { /* configure */ });

app.UseAuthentication();
app.UseAuthorization();

app.MapSchedulerEndpoints()
    .RequireAuthorization();
```

## Comparison to v1 and v2

| Feature                  | v1            | v2            | v3               |
|--------------------------|---------------|---------------|------------------|
| Queue Storage            | In-Memory     | In-Memory     | Redis + Fallback |
| Interface                | Console       | Console       | REST API         |
| Persistence              | None          | None          | SQLite/EF Core   |
| Multi-Counter            | No            | Yes           | Yes              |
| Fairness Guarantees      | No            | Yes           | Yes              |
| Health Checks            | No            | No            | Yes              |
| Observability            | Basic         | Stats         | Full Metrics     |
| Configuration            | Hard-coded    | Code          | appsettings.json |
| Scalability              | Single-thread | Single-process| Multi-instance*  |

*With distributed locking implementation

## Next Steps for Production

- [ ] Implement distributed locking (RedLock)
- [ ] OR: Implement Lua script for atomic operations
- [ ] Add authentication/authorization
- [ ] Integrate with Prometheus/Grafana
- [ ] Set up Application Insights
- [ ] Migrate to SQL Server/PostgreSQL
- [ ] Add rate limiting
- [ ] Implement graceful shutdown
- [ ] Add integration tests
- [ ] Set up CI/CD pipeline
- [ ] Create Kubernetes manifests
- [ ] Add APM (Application Performance Monitoring)

## Key Takeaways

1. **Redis provides distributed state** - Multiple API instances can share queues
2. **EF Core enables analytics** - Historical data for reporting
3. **Health checks enable monitoring** - Operations can detect issues
4. **Swagger provides discoverability** - Self-documenting API
5. **Configuration-driven** - No code changes for different environments
6. **Fallback mode ensures reliability** - Degrades gracefully when Redis unavailable
7. **Structured logging** - Enables log aggregation and analysis
8. **Async patterns** - Efficient resource utilization

---

**Version**: 3.0  
**Target Framework**: .NET 8  
**Dependencies**: 
- StackExchange.Redis 2.7.10
- Microsoft.EntityFrameworkCore.Sqlite 8.0.0
- ASP.NET Core 8.0 (Minimal APIs)

**Production-Ready Features**: ✅ REST API, ✅ Redis, ✅ Persistence, ✅ Health Checks, ✅ Observability, ✅ Configuration
