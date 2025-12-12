# Service Scheduler v1 - Simple In-Memory Implementation

## Overview

Version 1 is a basic, single-process implementation of the Service Scheduler that demonstrates the core 2:1 VIP:Regular serving ratio algorithm. It uses in-memory queues and provides an interactive console interface for testing.

## Key Features

- **2:1 VIP:Regular Ratio**: Enforces that for every 1 Regular customer served, 2 VIP customers are served
- **In-Memory Queues**: Simple, thread-unsafe implementation suitable for single-process demos
- **Clean Architecture**: Separation of concerns with Models, Queues, and Scheduling namespaces
- **Interactive Demo**: Console interface to manually test the scheduling logic
- **Comprehensive Tests**: xUnit tests validating the 2:1 ratio enforcement

## Project Structure

```
v1/
├── Models/
│   └── Ticket.cs              # Domain model for service tickets
├── Queues/
│   └── InMemoryQueue.cs       # In-memory FIFO queues for VIP and Regular
├── Scheduling/
│   ├── IScheduler.cs          # Scheduler interface
│   └── SimpleScheduler.cs     # 2:1 ratio implementation
├── Simulation/
│   └── DemoRunner.cs          # Interactive console demo
├── Tests/
│   └── SimpleSchedulerTests.cs # Unit tests
├── Program.cs                  # Entry point
└── v1.csproj                   # Project file
```

## How It Works

### The Algorithm

The `SimpleScheduler` maintains a counter (`_vipCountSinceLastRegular`) that tracks how many VIP customers have been served since the last Regular customer:

1. **Counter = 0-1**: Serve VIP customers (if available)
2. **Counter = 2**: Serve a Regular customer and reset counter to 0
3. **Fallback**: If only one queue has customers, serve from that queue

### Scheduling Rules

```csharp
if (_vipCountSinceLastRegular < 2 && VIP queue not empty)
    → Serve VIP, increment counter
else if (Regular queue not empty)
    → Serve Regular, reset counter to 0
else if (VIP queue not empty)
    → Serve VIP (fallback when no Regulars)
```

### Example Pattern

With 4 VIPs and 2 Regulars in queue:
```
1. VIP     (counter: 0 → 1)
2. VIP     (counter: 1 → 2)
3. Regular (counter: 2 → 0)
4. VIP     (counter: 0 → 1)
5. VIP     (counter: 1 → 2)
6. Regular (counter: 2 → 0)
```

## Running the Demo

### Prerequisites

- .NET 8 SDK

### Build and Run

```bash
cd v1
dotnet build
dotnet run
```

### Interactive Commands

Once running, you can use these commands:

- **V** - Add a VIP customer to the queue
- **R** - Add a Regular customer to the queue
- **N** - Serve the next customer (follows 2:1 ratio)
- **S** - Show current statistics (queue sizes, served counts, ratio)
- **A** - Run an automated demo (adds 4 VIP + 4 Regular, serves all)
- **H** - Show help
- **Q** - Quit

### Example Session

```
> V
✓ Added VIP ticket: a1b2c3d4e5f6...
  Queue: 1 VIP, 0 Regular

> V
✓ Added VIP ticket: f6e5d4c3b2a1...
  Queue: 2 VIP, 0 Regular

> R
✓ Added Regular ticket: 1a2b3c4d5e6f...
  Queue: 2 VIP, 1 Regular

> N
→ Serving: a1b2c3d4e5f6... (Vip)
  Wait time: 2.3s
  Total served: 1 (1 VIP, 0 Regular)
  Remaining: 1 VIP, 1 Regular

> N
→ Serving: f6e5d4c3b2a1... (Vip)
  Wait time: 1.8s
  Total served: 2 (2 VIP, 0 Regular)
  Remaining: 0 VIP, 1 Regular

> N
→ Serving: 1a2b3c4d5e6f... (Regular)
  Wait time: 0.5s
  Total served: 3 (2 VIP, 1 Regular)
  Remaining: 0 VIP, 0 Regular
```

## Running Tests

```bash
cd v1
dotnet test
```

### Test Coverage

The test suite verifies:

- ✅ Empty queue handling
- ✅ VIP-only queue behavior
- ✅ Regular-only queue behavior
- ✅ 2:1 ratio enforcement with mixed queues
- ✅ Counter reset after serving Regular
- ✅ Fallback when one queue is empty
- ✅ Ticket status transitions
- ✅ Statistical ratio accuracy over multiple serves

## Domain Model

### CustomerType Enum
```csharp
public enum CustomerType
{
    Vip,      // Priority customer (2:1 ratio)
    Regular   // Standard customer
}
```

### TicketStatus Enum
```csharp
public enum TicketStatus
{
    Waiting,  // Customer in queue
    Called,   // Ticket called for service
    Served,   // Service completed
    NoShow    // Customer didn't respond (not used in v1)
}
```

### Ticket Class
```csharp
public class Ticket
{
    Guid Id                      // Unique identifier
    CustomerType CustomerType    // VIP or Regular
    TicketStatus Status          // Current state
    DateTimeOffset CreatedAt     // When customer joined queue
    DateTimeOffset? CalledAt     // When ticket was called
    DateTimeOffset? ServedAt     // When service completed
}
```

## Limitations (by Design)

1. **Not Thread-Safe**: Single-process, single-threaded design
2. **No Persistence**: All data lost on restart
3. **No Fairness Guarantees**: Regular customers can wait indefinitely if VIPs keep arriving
4. **Single Counter**: Only supports one service counter
5. **No Configuration**: 2:1 ratio is hard-coded

These limitations are addressed in v2 and v3.

## Design Principles

- **SOLID**: Clear separation of interfaces and implementations
- **Testability**: All logic is unit-testable
- **Readability**: Heavily commented for educational purposes
- **Nullable Reference Types**: Enabled for better null safety
- **Immutability**: Where possible (e.g., Ticket creation properties)

## Next Steps

See **v2** for:
- Fairness guarantees (max wait time override)
- Multiple service counters
- Configurable weights
- Load simulation and statistics

See **v3** for:
- Redis-backed queues
- Web API
- EF Core persistence
- Health checks and observability
- Production-ready patterns

## Key Takeaways

1. The **2:1 ratio** is enforced by a simple counter that resets after serving a Regular customer
2. The algorithm **gracefully degrades** when only one queue has customers
3. The **FIFO order** is maintained within each priority level
4. The design is **extensible** - v2 and v3 build on the same interfaces

---

**Version**: 1.0  
**Target Framework**: .NET 8  
**Dependencies**: xUnit (testing only)
