using v2.Config;
using v2.Scheduling;
using v2.Simulation;

namespace v2;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Service Scheduler v2 - Fair Scheduling with Multi-Counter Support");
        Console.WriteLine();
        Console.WriteLine("Select mode:");
        Console.WriteLine("  1 - Run load simulation (default parameters)");
        Console.WriteLine("  2 - Run load simulation (custom parameters)");
        Console.WriteLine("  3 - Run load simulation (stress test with max-wait override)");
        Console.WriteLine();
        Console.Write("Choice (1-3): ");
        
        var choice = Console.ReadLine()?.Trim();

        switch (choice)
        {
            case "1":
            case "":
                RunDefaultSimulation();
                break;
            case "2":
                RunCustomSimulation();
                break;
            case "3":
                RunStressTest();
                break;
            default:
                Console.WriteLine("Invalid choice. Running default simulation.");
                RunDefaultSimulation();
                break;
        }
    }

    static void RunDefaultSimulation()
    {
        Console.WriteLine();
        Console.WriteLine("Running default simulation...");
        Console.WriteLine();

        var config = new SchedulerConfig
        {
            VipWeight = 2,
            RegularWeight = 1,
            MaxRegularWait = TimeSpan.FromMinutes(5)
        };

        var scheduler = new FairScheduler(config);
        var simulator = new LoadSimulator(scheduler, config);

        simulator.RunSimulation(
            durationSeconds: 60,
            vipArrivalProbability: 0.3,
            arrivalRatePerSecond: 0.5,
            serviceCounterCount: 3,
            avgServiceTimeSeconds: 5.0
        );
    }

    static void RunCustomSimulation()
    {
        Console.WriteLine();
        Console.WriteLine("Custom Simulation Parameters:");
        Console.WriteLine();

        Console.Write("Duration (seconds) [60]: ");
        var durationInput = Console.ReadLine();
        var duration = string.IsNullOrWhiteSpace(durationInput) ? 60 : int.Parse(durationInput);

        Console.Write("VIP arrival probability (0.0-1.0) [0.3]: ");
        var vipProbInput = Console.ReadLine();
        var vipProb = string.IsNullOrWhiteSpace(vipProbInput) ? 0.3 : double.Parse(vipProbInput);

        Console.Write("Arrival rate (customers/second) [0.5]: ");
        var arrivalRateInput = Console.ReadLine();
        var arrivalRate = string.IsNullOrWhiteSpace(arrivalRateInput) ? 0.5 : double.Parse(arrivalRateInput);

        Console.Write("Number of service counters [3]: ");
        var countersInput = Console.ReadLine();
        var counters = string.IsNullOrWhiteSpace(countersInput) ? 3 : int.Parse(countersInput);

        Console.Write("Average service time (seconds) [5.0]: ");
        var serviceTimeInput = Console.ReadLine();
        var serviceTime = string.IsNullOrWhiteSpace(serviceTimeInput) ? 5.0 : double.Parse(serviceTimeInput);

        Console.Write("VIP weight [2]: ");
        var vipWeightInput = Console.ReadLine();
        var vipWeight = string.IsNullOrWhiteSpace(vipWeightInput) ? 2 : int.Parse(vipWeightInput);

        Console.Write("Regular weight [1]: ");
        var regularWeightInput = Console.ReadLine();
        var regularWeight = string.IsNullOrWhiteSpace(regularWeightInput) ? 1 : int.Parse(regularWeightInput);

        Console.Write("Max Regular wait (minutes) [5.0]: ");
        var maxWaitInput = Console.ReadLine();
        var maxWait = string.IsNullOrWhiteSpace(maxWaitInput) ? 5.0 : double.Parse(maxWaitInput);

        Console.WriteLine();

        var config = new SchedulerConfig
        {
            VipWeight = vipWeight,
            RegularWeight = regularWeight,
            MaxRegularWait = TimeSpan.FromMinutes(maxWait)
        };

        var scheduler = new FairScheduler(config);
        var simulator = new LoadSimulator(scheduler, config);

        simulator.RunSimulation(
            durationSeconds: duration,
            vipArrivalProbability: vipProb,
            arrivalRatePerSecond: arrivalRate,
            serviceCounterCount: counters,
            avgServiceTimeSeconds: serviceTime
        );
    }

    static void RunStressTest()
    {
        Console.WriteLine();
        Console.WriteLine("Running stress test to trigger max-wait override...");
        Console.WriteLine("This simulates a scenario with high VIP traffic and few counters.");
        Console.WriteLine();

        var config = new SchedulerConfig
        {
            VipWeight = 3,
            RegularWeight = 1,
            MaxRegularWait = TimeSpan.FromSeconds(10) // Short max wait for demo
        };

        var scheduler = new FairScheduler(config);
        var simulator = new LoadSimulator(scheduler, config);

        simulator.RunSimulation(
            durationSeconds: 30,
            vipArrivalProbability: 0.7,  // 70% VIP arrivals
            arrivalRatePerSecond: 1.0,   // High arrival rate
            serviceCounterCount: 2,       // Few counters
            avgServiceTimeSeconds: 3.0
        );
    }
}
