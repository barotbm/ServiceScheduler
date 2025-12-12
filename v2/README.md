# Service Scheduler v2 - Fair Scheduling with Multi-Counter Support

## Overview

Version 2 enhances the basic scheduler with **fairness guarantees**, **configurable weights**, and **multi-counter support**. It introduces a max-wait override to prevent Regular customers from being starved, and provides comprehensive statistics for monitoring system performance.

## Key Features

- ✅ **Configurable Ratio**: VIP:Regular weights are no longer hard-coded (default 2:1, but customizable)
- ✅ **Max-Wait Fairness**: Regular customers waiting too long get priority override
- ✅ **Multi-Counter Support**: Multiple service counters can operate simultaneously
- ✅ **Comprehensive Statistics**: Track wait times, ratios, queue sizes, and override counts
- ✅ **Load Simulator**: Realistic simulation with random arrivals and multiple counters
- ✅ **Production-Ready Patterns**: Better separation of concerns and extensibility

## What's New in v2

### 1. Fairness Guarantees

```csharp
public class SchedulerConfig
{
    public int VipWeight { get; set; } = 2;
    public int RegularWeight { get; set; } = 1;
    public TimeSpan MaxRegularWait { get; set; } = TimeSpan.FromMinutes(5);
}
```

**Max-Wait Override**: If a Regular customer has been waiting longer than `MaxRegularWait`, they are served next **regardless** of the VIP:Regular ratio. This prevents starvation in high-VIP-traffic scenarios.

### 2. Multi-Counter Support

```csharp
Ticket? GetNextTicket(string counterId)
void MarkServed(Guid ticketId, string counterId)
```

Each service counter is tracked independently. Tickets record which counter served them, enabling:
- Parallel service processing
- Counter-specific analytics
- Realistic multi-station simulations

### 3. Statistics & Monitoring

```csharp
public record QueueStats
{
    public int TotalVipServed { get; init; }
    public int TotalRegularServed { get; init; }
    public TimeSpan AverageVipWait { get; init; }
    public TimeSpan AverageRegularWait { get; init; }
    public double ActualRatio { get; init; }
    public int MaxWaitOverrides { get; init; }
    // ... more
}
```

Comprehensive metrics for understanding system behavior under load.

## Project Structure

```
v2/
├── Models/
│   ├── Ticket.cs              # Enhanced with counter tracking
│   └── ServiceCounter.cs      # New: represents service stations
├── Queues/
│   └── InMemoryQueue.cs       # Same as v1
├── Scheduling/
│   ├── IScheduler.cs          # Enhanced interface with stats
│   └── FairScheduler.cs       # Fair scheduling with max-wait override
├── Config/
│   └── SchedulerConfig.cs     # New: configurable weights and limits
├── Simulation/
│   └── LoadSimulator.cs       # New: realistic load testing
├── Program.cs                  # Interactive simulation modes
└── v2.csproj                   # Project file
```

## How It Works

### The Fair Scheduling Algorithm

```
Priority 1: Max-Wait Override
   if oldest_regular.wait_time >= MaxRegularWait:
       serve Regular (prevents starvation)
       
Priority 2: Weight-Based Ratio
   if vip_count_since_last_regular < VipWeight and VIP_queue_not_empty:
       serve VIP
   else if Regular_queue_not_empty:
       serve Regular, reset counter
       
Priority 3: Fallback
   serve from whichever queue has customers
```

### Example with Config (3:1 ratio, 5min max-wait)

```csharp
var config = new SchedulerConfig
{
    VipWeight = 3,
    RegularWeight = 1,
    MaxRegularWait = TimeSpan.FromMinutes(5)
};
```

**Normal pattern**: VIP, VIP, VIP, Regular, VIP, VIP, VIP, Regular...

**Override scenario**: If a Regular has waited 5+ minutes:
- Pattern becomes: VIP, VIP, **Regular** (override!), VIP, VIP, VIP, Regular...

## Running the Simulation

### Prerequisites

- .NET 8 SDK

### Build and Run

```bash
cd v2
dotnet build
dotnet run
```

### Simulation Modes

#### Mode 1: Default Simulation
```
Duration: 60s
VIP Probability: 30%
Arrival Rate: 0.5 customers/second
Counters: 3
Config: 2:1 ratio, 5min max-wait
```

#### Mode 2: Custom Parameters
Prompts for all parameters interactively.

#### Mode 3: Stress Test
```
Duration: 30s
VIP Probability: 70% (high VIP traffic)
Arrival Rate: 1.0 customers/second
Counters: 2 (limited capacity)
Max Wait: 10s (short, to trigger overrides)
```

This mode **deliberately** creates conditions where Regular customers must wait, demonstrating the max-wait fairness mechanism.

### Sample Output

```
╔════════════════════════════════════════════════════════╗
║         Service Scheduler v2 - Load Simulator         ║
╚════════════════════════════════════════════════════════╝

Simulation Parameters:
  Duration: 60s
  VIP Arrival Probability: 30%
  Arrival Rate: 0.50 customers/second
  Service Counters: 3
  Avg Service Time: 5.0s
  Scheduler Config: VIP:Regular = 2:1, MaxWait = 5.0min

═══════════════════════════════════════════════════════
                  SIMULATION RESULTS                   
═══════════════════════════════════════════════════════

📊 Service Statistics:
   Total Served: 28
   ├─ VIP: 19
   └─ Regular: 9

⏱️  Wait Time Statistics:
   Average VIP Wait: 2.34s
   Average Regular Wait: 3.12s

📈 Queue Statistics:
   Remaining VIP: 2
   Remaining Regular: 1

🎯 Ratio Analysis:
   Target Ratio: 2:1
   Actual Ratio: 2.11:1
   Deviation: 5.5%

⚖️  Fairness:
   Max-Wait Overrides: 0

📅 Sample Timeline (first 20 events):
   [   0.3s] 📥 👤 Regular arrives (Ticket: 1a2b3c...)
   [   1.2s] 📥 ⭐ Vip arrives (Ticket: 4d5e6f...)
   [   1.2s] ▶️ 👤 Regular service starts at Counter-1 (Wait: 0.9s)
   [   1.2s] ▶️ ⭐ Vip service starts at Counter-2 (Wait: 0.0s)
   ...
```

## Domain Model Changes

### ServiceCounter

```csharp
public class ServiceCounter
{
    string Id                           // e.g., "Counter-1"
    CounterStatus Status                // Idle or Busy
    Guid? CurrentTicketId               // Ticket being served
    DateTimeOffset? ServiceStartedAt    // When service began
    
    void AssignTicket(Guid ticketId)
    void CompleteService()
}
```

### Enhanced Ticket

```csharp
public class Ticket
{
    // ... existing fields from v1 ...
    string? CounterId { get; set; }  // New: which counter is serving this ticket
}
```

## Configuration Guide

### Typical Scenarios

**High VIP Priority (3:1)**
```csharp
new SchedulerConfig
{
    VipWeight = 3,
    RegularWeight = 1,
    MaxRegularWait = TimeSpan.FromMinutes(10)
}
```

**More Balanced (1:1 with VIP preference)**
```csharp
new SchedulerConfig
{
    VipWeight = 1,
    RegularWeight = 1,
    MaxRegularWait = TimeSpan.FromMinutes(3)
}
```

**Strict Fairness (short max-wait)**
```csharp
new SchedulerConfig
{
    VipWeight = 2,
    RegularWeight = 1,
    MaxRegularWait = TimeSpan.FromMinutes(2)  // Tight constraint
}
```

## Limitations

1. **Still Single-Process**: No distributed coordination
2. **No Persistence**: All data in-memory
3. **Simulated Service Times**: Real-world integration would require actual service completion callbacks
4. **No Real-Time API**: Console-based simulation only

These are addressed in **v3**.

## Testing

The load simulator serves as both a demo and a testing tool. Key metrics to observe:

- **Ratio Deviation**: How close actual ratio matches target
- **Wait Time Fairness**: Are Regular customers waiting excessively?
- **Override Count**: How often does max-wait kick in?
- **Queue Sizes**: Are customers accumulating (sign of insufficient capacity)?

## Design Highlights

### Separation of Concerns
- `SchedulerConfig`: Configuration data
- `FairScheduler`: Scheduling logic
- `LoadSimulator`: Testing infrastructure
- `QueueStats`: Monitoring data

### Extensibility Points
- Config can be loaded from files/environment
- Stats can be exported to monitoring systems
- Scheduler can be swapped with alternative implementations
- Simulation events could be logged for analysis

## Next Steps

See **v3** for:
- Redis-backed queues (distributed state)
- REST API for web/mobile integration
- EF Core persistence for analytics
- Health checks and observability
- Production-ready infrastructure patterns

## Key Takeaways

1. **Fairness matters**: Max-wait override prevents starvation
2. **Configuration enables flexibility**: Same code, different behaviors
3. **Multi-counter support**: More realistic operational model
4. **Statistics inform optimization**: Data-driven capacity planning
5. **Simulation validates logic**: Catch edge cases before production

---

**Version**: 2.0  
**Target Framework**: .NET 8  
**Dependencies**: xUnit (testing only)  
**Enhancements over v1**: Fairness guarantees, multi-counter, statistics, load simulation
