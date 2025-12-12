using v1.Scheduling;
using v1.Simulation;

namespace v1;

class Program
{
    static void Main(string[] args)
    {
        // Create the scheduler
        var scheduler = new SimpleScheduler();

        // Run the interactive demo
        var demo = new DemoRunner(scheduler);
        demo.Run();
    }
}
