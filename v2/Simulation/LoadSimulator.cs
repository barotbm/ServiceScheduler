using v2.Config;
using v2.Models;
using v2.Scheduling;

namespace v2.Simulation;

/// <summary>
/// Load simulator for testing the scheduler under realistic multi-counter scenarios.
/// Simulates random customer arrivals and multiple service counters operating concurrently.
/// </summary>
public class LoadSimulator
{
    private readonly IScheduler _scheduler;
    private readonly SchedulerConfig _config;
    private readonly Random _random = new();
    private readonly List<SimulationEvent> _timeline = new();

    public LoadSimulator(IScheduler scheduler, SchedulerConfig config)
    {
        _scheduler = scheduler;
        _config = config;
    }

    /// <summary>
    /// Runs a simulation with the specified parameters.
    /// </summary>
    /// <param name="durationSeconds">How long to simulate (in seconds).</param>
    /// <param name="vipArrivalProbability">Probability that an arriving customer is VIP (0.0-1.0).</param>
    /// <param name="arrivalRatePerSecond">Average number of customers arriving per second.</param>
    /// <param name="serviceCounterCount">Number of service counters.</param>
    /// <param name="avgServiceTimeSeconds">Average time to serve a customer (in seconds).</param>
    public void RunSimulation(
        int durationSeconds = 60,
        double vipArrivalProbability = 0.3,
        double arrivalRatePerSecond = 0.5,
        int serviceCounterCount = 3,
        double avgServiceTimeSeconds = 5.0)
    {
        Console.WriteLine("╔════════════════════════════════════════════════════════╗");
        Console.WriteLine("║         Service Scheduler v2 - Load Simulator         ║");
        Console.WriteLine("╚════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("Simulation Parameters:");
        Console.WriteLine($"  Duration: {durationSeconds}s");
        Console.WriteLine($"  VIP Arrival Probability: {vipArrivalProbability:P0}");
        Console.WriteLine($"  Arrival Rate: {arrivalRatePerSecond:F2} customers/second");
        Console.WriteLine($"  Service Counters: {serviceCounterCount}");
        Console.WriteLine($"  Avg Service Time: {avgServiceTimeSeconds:F1}s");
        Console.WriteLine($"  Scheduler Config: {_config}");
        Console.WriteLine();
        Console.WriteLine("Starting simulation...");
        Console.WriteLine();

        // Create service counters
        var counters = Enumerable.Range(1, serviceCounterCount)
            .Select(i => new ServiceCounter($"Counter-{i}"))
            .ToList();

        var currentTime = 0.0;
        var nextArrivalTime = GetNextArrivalTime(arrivalRatePerSecond);

        // Simulation loop
        while (currentTime < durationSeconds)
        {
            // Process customer arrivals
            while (nextArrivalTime <= currentTime)
            {
                var isVip = _random.NextDouble() < vipArrivalProbability;
                var ticket = _scheduler.AddTicket(isVip ? CustomerType.Vip : CustomerType.Regular);
                
                _timeline.Add(new SimulationEvent
                {
                    Time = currentTime,
                    Type = EventType.Arrival,
                    TicketId = ticket.Id,
                    CustomerType = ticket.CustomerType
                });

                nextArrivalTime += GetNextArrivalTime(arrivalRatePerSecond);
            }

            // Process service counters
            foreach (var counter in counters)
            {
                if (counter.Status == CounterStatus.Idle)
                {
                    // Try to get next customer
                    var ticket = _scheduler.GetNextTicket(counter.Id);
                    if (ticket != null)
                    {
                        counter.AssignTicket(ticket.Id);
                        
                        _timeline.Add(new SimulationEvent
                        {
                            Time = currentTime,
                            Type = EventType.ServiceStart,
                            TicketId = ticket.Id,
                            CustomerType = ticket.CustomerType,
                            CounterId = counter.Id,
                            WaitTime = ticket.GetWaitTime()
                        });

                        // Schedule completion
                        var serviceTime = GetServiceTime(avgServiceTimeSeconds);
                        var completionTime = currentTime + serviceTime;

                        // We'll complete immediately for simplicity in this simulation
                        _scheduler.MarkServed(ticket.Id, counter.Id);
                        counter.CompleteService();
                        
                        _timeline.Add(new SimulationEvent
                        {
                            Time = completionTime,
                            Type = EventType.ServiceComplete,
                            TicketId = ticket.Id,
                            CustomerType = ticket.CustomerType,
                            CounterId = counter.Id
                        });
                    }
                }
            }

            currentTime += 0.1; // Advance time by 100ms
        }

        // Print results
        PrintSimulationResults();
    }

    private double GetNextArrivalTime(double rate)
    {
        // Exponential distribution for inter-arrival times
        return -Math.Log(1.0 - _random.NextDouble()) / rate;
    }

    private double GetServiceTime(double avgTime)
    {
        // Exponential distribution for service times
        return -Math.Log(1.0 - _random.NextDouble()) * avgTime;
    }

    private void PrintSimulationResults()
    {
        Console.WriteLine("═══════════════════════════════════════════════════════");
        Console.WriteLine("                  SIMULATION RESULTS                   ");
        Console.WriteLine("═══════════════════════════════════════════════════════");
        Console.WriteLine();

        // Get stats
        var stats = _scheduler.GetStats();

        Console.WriteLine("📊 Service Statistics:");
        Console.WriteLine($"   Total Served: {stats.TotalServed}");
        Console.WriteLine($"   ├─ VIP: {stats.TotalVipServed}");
        Console.WriteLine($"   └─ Regular: {stats.TotalRegularServed}");
        Console.WriteLine();

        Console.WriteLine("⏱️  Wait Time Statistics:");
        Console.WriteLine($"   Average VIP Wait: {stats.AverageVipWait.TotalSeconds:F2}s");
        Console.WriteLine($"   Average Regular Wait: {stats.AverageRegularWait.TotalSeconds:F2}s");
        Console.WriteLine();

        Console.WriteLine("📈 Queue Statistics:");
        Console.WriteLine($"   Remaining VIP: {stats.CurrentVipQueueSize}");
        Console.WriteLine($"   Remaining Regular: {stats.CurrentRegularQueueSize}");
        Console.WriteLine();

        Console.WriteLine("🎯 Ratio Analysis:");
        Console.WriteLine($"   Target Ratio: {_config.GetRatioDescription()}");
        Console.WriteLine($"   Actual Ratio: {stats.ActualRatio:F2}:1");
        
        var targetRatio = (double)_config.VipWeight / _config.RegularWeight;
        var ratioDeviation = Math.Abs(stats.ActualRatio - targetRatio);
        var deviationPercent = targetRatio > 0 ? (ratioDeviation / targetRatio) * 100 : 0;
        
        Console.WriteLine($"   Deviation: {deviationPercent:F1}%");
        Console.WriteLine();

        Console.WriteLine("⚖️  Fairness:");
        Console.WriteLine($"   Max-Wait Overrides: {stats.MaxWaitOverrides}");
        if (stats.MaxWaitOverrides > 0)
        {
            Console.WriteLine($"   (Regular customers were prioritized {stats.MaxWaitOverrides} times due to long wait)");
        }
        Console.WriteLine();

        // Print sample timeline (first 20 events)
        Console.WriteLine("📅 Sample Timeline (first 20 events):");
        Console.WriteLine();
        
        var eventsToShow = _timeline.OrderBy(e => e.Time).Take(20);
        foreach (var evt in eventsToShow)
        {
            Console.WriteLine(evt.ToString());
        }

        if (_timeline.Count > 20)
        {
            Console.WriteLine($"   ... and {_timeline.Count - 20} more events");
        }

        Console.WriteLine();
        Console.WriteLine("═══════════════════════════════════════════════════════");
    }

    private enum EventType
    {
        Arrival,
        ServiceStart,
        ServiceComplete
    }

    private class SimulationEvent
    {
        public double Time { get; init; }
        public EventType Type { get; init; }
        public Guid TicketId { get; init; }
        public CustomerType CustomerType { get; init; }
        public string? CounterId { get; init; }
        public TimeSpan? WaitTime { get; init; }

        public override string ToString()
        {
            var typeIcon = Type switch
            {
                EventType.Arrival => "📥",
                EventType.ServiceStart => "▶️",
                EventType.ServiceComplete => "✅",
                _ => "  "
            };

            var customerIcon = CustomerType == CustomerType.Vip ? "⭐" : "👤";

            return Type switch
            {
                EventType.Arrival => 
                    $"   [{Time,6:F1}s] {typeIcon} {customerIcon} {CustomerType} arrives (Ticket: {TicketId:N})",
                EventType.ServiceStart => 
                    $"   [{Time,6:F1}s] {typeIcon} {customerIcon} {CustomerType} service starts at {CounterId} (Wait: {WaitTime!.Value.TotalSeconds:F1}s)",
                EventType.ServiceComplete => 
                    $"   [{Time,6:F1}s] {typeIcon} {customerIcon} {CustomerType} service complete at {CounterId}",
                _ => ""
            };
        }
    }
}
