# Quick Start Guide

## Prerequisites

- .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
- (Optional) Redis: For v3, either install locally or use Docker
- (Optional) VS Code or Visual Studio

## Run All Versions

### Version 1 - Simple Scheduler

```powershell
cd v1
dotnet restore
dotnet build
dotnet run
```

**What to do**: 
- Press `A` for automatic demo (recommended first time)
- Press `V` to add VIP, `R` to add Regular, `N` to serve next
- Press `S` to see statistics
- Observe the 2:1 VIP:Regular pattern

**Run tests**:
```powershell
dotnet test
```

---

### Version 2 - Fair Scheduler with Load Simulation

```powershell
cd v2
dotnet restore
dotnet build
dotnet run
```

**What to do**:
- Option 1: Run default simulation (60s, 30% VIP, 3 counters)
- Option 2: Custom parameters (experiment!)
- Option 3: Stress test (triggers max-wait override)

Watch the statistics at the end to see actual ratio vs. target.

---

### Version 3 - Production API

**Option A: Without Redis (Fallback Mode)**
```powershell
cd v3
dotnet restore
dotnet build
dotnet run
```

API starts at http://localhost:5000  
Swagger UI at http://localhost:5000/swagger

**Option B: With Redis (Recommended)**

Start Redis first:
```powershell
# Using Docker (easiest)
docker run -d -p 6379:6379 --name redis redis:latest

# Then start the API
cd v3
dotnet run
```

**Test the API**:

```powershell
# Create VIP ticket
Invoke-RestMethod -Uri "http://localhost:5000/api/scheduler/tickets" `
  -Method Post `
  -ContentType "application/json" `
  -Body '{"customerType":"Vip"}'

# Create Regular ticket
Invoke-RestMethod -Uri "http://localhost:5000/api/scheduler/tickets" `
  -Method Post `
  -ContentType "application/json" `
  -Body '{"customerType":"Regular"}'

# Get next customer for Counter-1
Invoke-RestMethod -Uri "http://localhost:5000/api/scheduler/next-customer?counterId=Counter-1" `
  -Method Post

# Get statistics
Invoke-RestMethod -Uri "http://localhost:5000/api/scheduler/stats"

# Check health
Invoke-RestMethod -Uri "http://localhost:5000/health"
```

Or use **Swagger UI** at http://localhost:5000/swagger for interactive testing.

---

## Troubleshooting

### "dotnet command not found"
Install .NET 8 SDK from https://dotnet.microsoft.com/download

### v3: "Failed to connect to Redis"
Either:
1. Start Redis: `docker run -d -p 6379:6379 redis`
2. Or let it use fallback mode (already configured)

### v3: Database errors
The SQLite database is created automatically. If issues persist:
```powershell
Remove-Item scheduler.db -ErrorAction SilentlyContinue
dotnet run
```

### Port 5000 already in use (v3)
Edit `Properties/launchSettings.json` or run with:
```powershell
dotnet run --urls "http://localhost:5001"
```

---

## Next Steps

1. **Understand v1**: Read the code comments and run unit tests
2. **Experiment with v2**: Try different configs and observe behavior
3. **Deploy v3**: Follow the v3/README.md for production deployment

## Learning Path

```
v1 (30 min)  →  v2 (45 min)  →  v3 (1-2 hours)
  ↓               ↓                ↓
Algorithm      Fairness        Production
Basics         Testing         Deployment
```

**Read the READMEs**: Each version has detailed documentation explaining the design decisions and how to extend it.

---

**Questions?** Check the README.md files in each version folder.
