using v1.Models;
using v1.Scheduling;

namespace v1.Simulation;

/// <summary>
/// Interactive console demo for the Service Scheduler.
/// Allows manual testing of the 2:1 VIP:Regular scheduling pattern.
/// </summary>
public class DemoRunner
{
    private readonly IScheduler _scheduler;
    private int _totalServed = 0;
    private int _vipServed = 0;
    private int _regularServed = 0;

    public DemoRunner(IScheduler scheduler)
    {
        _scheduler = scheduler;
    }

    /// <summary>
    /// Runs the interactive demo loop.
    /// </summary>
    public void Run()
    {
        Console.WriteLine("==============================================");
        Console.WriteLine("  Service Scheduler v1 - Interactive Demo");
        Console.WriteLine("==============================================");
        Console.WriteLine();
        Console.WriteLine("This demo shows a 2:1 VIP:Regular serving ratio.");
        Console.WriteLine();
        PrintHelp();

        bool running = true;
        while (running)
        {
            Console.WriteLine();
            Console.Write("> ");
            var input = Console.ReadLine()?.ToUpper().Trim();

            try
            {
                switch (input)
                {
                    case "V":
                        AddVip();
                        break;
                    case "R":
                        AddRegular();
                        break;
                    case "N":
                        ServeNext();
                        break;
                    case "S":
                        ShowStats();
                        break;
                    case "A":
                        RunAutoDemo();
                        break;
                    case "H":
                        PrintHelp();
                        break;
                    case "Q":
                        running = false;
                        Console.WriteLine("Goodbye!");
                        break;
                    default:
                        Console.WriteLine("Unknown command. Press H for help.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }
    }

    private void AddVip()
    {
        var ticket = _scheduler.AddTicket(CustomerType.Vip);
        var (vipCount, regularCount) = _scheduler.GetQueueCounts();
        Console.WriteLine($"✓ Added VIP ticket: {ticket.Id:N}");
        Console.WriteLine($"  Queue: {vipCount} VIP, {regularCount} Regular");
    }

    private void AddRegular()
    {
        var ticket = _scheduler.AddTicket(CustomerType.Regular);
        var (vipCount, regularCount) = _scheduler.GetQueueCounts();
        Console.WriteLine($"✓ Added Regular ticket: {ticket.Id:N}");
        Console.WriteLine($"  Queue: {vipCount} VIP, {regularCount} Regular");
    }

    private void ServeNext()
    {
        var (vipCount, regularCount) = _scheduler.GetQueueCounts();
        
        if (vipCount == 0 && regularCount == 0)
        {
            Console.WriteLine("⚠ No customers in queue.");
            return;
        }

        var ticket = _scheduler.GetNextTicket();
        
        if (ticket == null)
        {
            Console.WriteLine("⚠ No ticket returned (unexpected).");
            return;
        }

        // Mark as served
        _scheduler.MarkServed(ticket.Id);
        
        // Update stats
        _totalServed++;
        if (ticket.CustomerType == CustomerType.Vip)
        {
            _vipServed++;
        }
        else
        {
            _regularServed++;
        }

        // Display service info
        Console.WriteLine($"→ Serving: {ticket.Id:N} ({ticket.CustomerType})");
        Console.WriteLine($"  Wait time: {ticket.GetWaitTime().TotalSeconds:F1}s");
        Console.WriteLine($"  Total served: {_totalServed} ({_vipServed} VIP, {_regularServed} Regular)");
        
        var (newVipCount, newRegularCount) = _scheduler.GetQueueCounts();
        Console.WriteLine($"  Remaining: {newVipCount} VIP, {newRegularCount} Regular");
    }

    private void ShowStats()
    {
        var (vipCount, regularCount) = _scheduler.GetQueueCounts();
        
        Console.WriteLine();
        Console.WriteLine("=== Current Statistics ===");
        Console.WriteLine($"Queue: {vipCount} VIP, {regularCount} Regular");
        Console.WriteLine($"Total served: {_totalServed}");
        Console.WriteLine($"  VIP served: {_vipServed}");
        Console.WriteLine($"  Regular served: {_regularServed}");
        
        if (_regularServed > 0)
        {
            double ratio = (double)_vipServed / _regularServed;
            Console.WriteLine($"  Actual ratio: {ratio:F2}:1 (target: 2:1)");
        }
        Console.WriteLine();
    }

    private void RunAutoDemo()
    {
        Console.WriteLine();
        Console.WriteLine("=== Running Auto Demo ===");
        Console.WriteLine("Adding 4 VIP and 4 Regular customers, then serving all...");
        Console.WriteLine();

        // Add customers
        for (int i = 0; i < 4; i++)
        {
            _scheduler.AddTicket(CustomerType.Vip);
            _scheduler.AddTicket(CustomerType.Regular);
        }

        Console.WriteLine("Added 4 VIP and 4 Regular customers.");
        Console.WriteLine();
        Console.WriteLine("Serving pattern:");

        // Serve all customers
        int count = 1;
        Ticket? ticket;
        while ((ticket = _scheduler.GetNextTicket()) != null)
        {
            _scheduler.MarkServed(ticket.Id);
            
            _totalServed++;
            if (ticket.CustomerType == CustomerType.Vip)
            {
                _vipServed++;
                Console.WriteLine($"{count}. VIP   ({ticket.Id:N})");
            }
            else
            {
                _regularServed++;
                Console.WriteLine($"{count}. Regular ({ticket.Id:N})");
            }
            
            count++;
        }

        Console.WriteLine();
        Console.WriteLine("Expected pattern: VIP, VIP, Regular, VIP, VIP, Regular, ...");
        ShowStats();
    }

    private void PrintHelp()
    {
        Console.WriteLine("Commands:");
        Console.WriteLine("  V - Add VIP customer");
        Console.WriteLine("  R - Add Regular customer");
        Console.WriteLine("  N - Serve next customer");
        Console.WriteLine("  S - Show statistics");
        Console.WriteLine("  A - Run auto demo");
        Console.WriteLine("  H - Show this help");
        Console.WriteLine("  Q - Quit");
    }
}
