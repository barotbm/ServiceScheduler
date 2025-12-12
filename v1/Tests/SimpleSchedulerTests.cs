using Xunit;
using v1.Models;
using v1.Scheduling;

namespace v1.Tests;

/// <summary>
/// Unit tests for SimpleScheduler to verify the 2:1 VIP:Regular serving ratio.
/// </summary>
public class SimpleSchedulerTests
{
    [Fact]
    public void GetNextTicket_EmptyQueue_ReturnsNull()
    {
        // Arrange
        var scheduler = new SimpleScheduler();

        // Act
        var ticket = scheduler.GetNextTicket();

        // Assert
        Assert.Null(ticket);
    }

    [Fact]
    public void GetNextTicket_OnlyVips_ServesAllVips()
    {
        // Arrange
        var scheduler = new SimpleScheduler();
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);

        // Act & Assert
        var ticket1 = scheduler.GetNextTicket();
        Assert.NotNull(ticket1);
        Assert.Equal(CustomerType.Vip, ticket1.CustomerType);

        var ticket2 = scheduler.GetNextTicket();
        Assert.NotNull(ticket2);
        Assert.Equal(CustomerType.Vip, ticket2.CustomerType);

        var ticket3 = scheduler.GetNextTicket();
        Assert.NotNull(ticket3);
        Assert.Equal(CustomerType.Vip, ticket3.CustomerType);

        var ticket4 = scheduler.GetNextTicket();
        Assert.Null(ticket4);
    }

    [Fact]
    public void GetNextTicket_OnlyRegulars_ServesAllRegulars()
    {
        // Arrange
        var scheduler = new SimpleScheduler();
        scheduler.AddTicket(CustomerType.Regular);
        scheduler.AddTicket(CustomerType.Regular);

        // Act & Assert
        var ticket1 = scheduler.GetNextTicket();
        Assert.NotNull(ticket1);
        Assert.Equal(CustomerType.Regular, ticket1.CustomerType);

        var ticket2 = scheduler.GetNextTicket();
        Assert.NotNull(ticket2);
        Assert.Equal(CustomerType.Regular, ticket2.CustomerType);

        var ticket3 = scheduler.GetNextTicket();
        Assert.Null(ticket3);
    }

    [Fact]
    public void GetNextTicket_MixedQueue_Enforces2To1Ratio()
    {
        // Arrange: Add 4 VIPs and 2 Regulars
        var scheduler = new SimpleScheduler();
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Regular);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Regular);

        // Act & Assert: Expected pattern is VIP, VIP, Regular, VIP, VIP, Regular
        var ticket1 = scheduler.GetNextTicket();
        Assert.NotNull(ticket1);
        Assert.Equal(CustomerType.Vip, ticket1.CustomerType);

        var ticket2 = scheduler.GetNextTicket();
        Assert.NotNull(ticket2);
        Assert.Equal(CustomerType.Vip, ticket2.CustomerType);

        var ticket3 = scheduler.GetNextTicket();
        Assert.NotNull(ticket3);
        Assert.Equal(CustomerType.Regular, ticket3.CustomerType);

        var ticket4 = scheduler.GetNextTicket();
        Assert.NotNull(ticket4);
        Assert.Equal(CustomerType.Vip, ticket4.CustomerType);

        var ticket5 = scheduler.GetNextTicket();
        Assert.NotNull(ticket5);
        Assert.Equal(CustomerType.Vip, ticket5.CustomerType);

        var ticket6 = scheduler.GetNextTicket();
        Assert.NotNull(ticket6);
        Assert.Equal(CustomerType.Regular, ticket6.CustomerType);
    }

    [Fact]
    public void GetNextTicket_TwoVipsThenRegularArrives_ServesRegularThird()
    {
        // Arrange: Start with 2 VIPs
        var scheduler = new SimpleScheduler();
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);

        // Act: Serve 2 VIPs
        var vip1 = scheduler.GetNextTicket();
        var vip2 = scheduler.GetNextTicket();

        // Now add a Regular
        scheduler.AddTicket(CustomerType.Regular);
        scheduler.AddTicket(CustomerType.Vip);

        // Assert: Next should be Regular (ratio enforcement)
        var next = scheduler.GetNextTicket();
        Assert.NotNull(next);
        Assert.Equal(CustomerType.Regular, next.CustomerType);
    }

    [Fact]
    public void GetNextTicket_CounterResetsAfterRegular()
    {
        // Arrange
        var scheduler = new SimpleScheduler();
        
        // Add VIP, VIP, Regular
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Regular);

        // Serve VIP, VIP, Regular (completes one cycle)
        scheduler.GetNextTicket(); // VIP
        scheduler.GetNextTicket(); // VIP
        scheduler.GetNextTicket(); // Regular

        // Add more customers
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Regular);

        // Act: Counter should have reset, so VIP should be served
        var next = scheduler.GetNextTicket();

        // Assert
        Assert.NotNull(next);
        Assert.Equal(CustomerType.Vip, next.CustomerType);
    }

    [Fact]
    public void GetNextTicket_NoRegularsAvailable_ContinuesServingVips()
    {
        // Arrange: 2 VIPs served, then only VIPs in queue
        var scheduler = new SimpleScheduler();
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);

        // Act: Serve all 4 VIPs (even though counter would prefer Regular after 2)
        var ticket1 = scheduler.GetNextTicket();
        var ticket2 = scheduler.GetNextTicket();
        var ticket3 = scheduler.GetNextTicket();
        var ticket4 = scheduler.GetNextTicket();

        // Assert: All should be VIPs
        Assert.Equal(CustomerType.Vip, ticket1!.CustomerType);
        Assert.Equal(CustomerType.Vip, ticket2!.CustomerType);
        Assert.Equal(CustomerType.Vip, ticket3!.CustomerType);
        Assert.Equal(CustomerType.Vip, ticket4!.CustomerType);
    }

    [Fact]
    public void MarkServed_UpdatesTicketStatus()
    {
        // Arrange
        var scheduler = new SimpleScheduler();
        var ticket = scheduler.AddTicket(CustomerType.Vip);
        var ticketId = ticket.Id;

        // Act
        var servedTicket = scheduler.GetNextTicket();
        scheduler.MarkServed(ticketId);

        // Assert
        Assert.Equal(TicketStatus.Served, ticket.Status);
        Assert.NotNull(ticket.ServedAt);
    }

    [Fact]
    public void AddTicket_CreatesTicketWithCorrectType()
    {
        // Arrange
        var scheduler = new SimpleScheduler();

        // Act
        var vipTicket = scheduler.AddTicket(CustomerType.Vip);
        var regularTicket = scheduler.AddTicket(CustomerType.Regular);

        // Assert
        Assert.Equal(CustomerType.Vip, vipTicket.CustomerType);
        Assert.Equal(TicketStatus.Waiting, vipTicket.Status);
        Assert.Equal(CustomerType.Regular, regularTicket.CustomerType);
        Assert.Equal(TicketStatus.Waiting, regularTicket.Status);
    }

    [Fact]
    public void GetNextTicket_UpdatesTicketStatus()
    {
        // Arrange
        var scheduler = new SimpleScheduler();
        var ticket = scheduler.AddTicket(CustomerType.Vip);

        // Act
        var servedTicket = scheduler.GetNextTicket();

        // Assert
        Assert.NotNull(servedTicket);
        Assert.Equal(TicketStatus.Called, servedTicket.Status);
        Assert.NotNull(servedTicket.CalledAt);
    }

    [Fact]
    public void GetQueueCounts_ReturnsCorrectCounts()
    {
        // Arrange
        var scheduler = new SimpleScheduler();
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Vip);
        scheduler.AddTicket(CustomerType.Regular);

        // Act
        var (vipCount, regularCount) = scheduler.GetQueueCounts();

        // Assert
        Assert.Equal(2, vipCount);
        Assert.Equal(1, regularCount);

        // Serve one VIP
        scheduler.GetNextTicket();
        (vipCount, regularCount) = scheduler.GetQueueCounts();

        Assert.Equal(1, vipCount);
        Assert.Equal(1, regularCount);
    }

    [Fact]
    public void CompleteScenario_VerifiesExact2To1Ratio()
    {
        // Arrange: Add many customers to verify statistical ratio
        var scheduler = new SimpleScheduler();
        
        for (int i = 0; i < 6; i++)
        {
            scheduler.AddTicket(CustomerType.Vip);
        }
        for (int i = 0; i < 3; i++)
        {
            scheduler.AddTicket(CustomerType.Regular);
        }

        // Act: Serve all customers
        int vipCount = 0;
        int regularCount = 0;
        var servedOrder = new List<CustomerType>();

        Ticket? ticket;
        while ((ticket = scheduler.GetNextTicket()) != null)
        {
            servedOrder.Add(ticket.CustomerType);
            if (ticket.CustomerType == CustomerType.Vip)
                vipCount++;
            else
                regularCount++;
        }

        // Assert: Verify 2:1 ratio
        Assert.Equal(6, vipCount);
        Assert.Equal(3, regularCount);
        Assert.Equal(2.0, (double)vipCount / regularCount);

        // Verify pattern: should be VIP, VIP, Reg, VIP, VIP, Reg, VIP, VIP, Reg
        Assert.Equal(CustomerType.Vip, servedOrder[0]);
        Assert.Equal(CustomerType.Vip, servedOrder[1]);
        Assert.Equal(CustomerType.Regular, servedOrder[2]);
        Assert.Equal(CustomerType.Vip, servedOrder[3]);
        Assert.Equal(CustomerType.Vip, servedOrder[4]);
        Assert.Equal(CustomerType.Regular, servedOrder[5]);
        Assert.Equal(CustomerType.Vip, servedOrder[6]);
        Assert.Equal(CustomerType.Vip, servedOrder[7]);
        Assert.Equal(CustomerType.Regular, servedOrder[8]);
    }
}
