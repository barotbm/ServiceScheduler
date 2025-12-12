using Microsoft.EntityFrameworkCore;
using v3.Models;

namespace v3.Persistence;

/// <summary>
/// Entity Framework Core DbContext for the scheduler.
/// Manages ticket persistence and provides querying capabilities.
/// </summary>
public class SchedulerDbContext : DbContext
{
    public SchedulerDbContext(DbContextOptions<SchedulerDbContext> options)
        : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .IsRequired();

            entity.Property(e => e.CustomerType)
                .IsRequired()
                .HasConversion<string>(); // Store enum as string

            entity.Property(e => e.Status)
                .IsRequired()
                .HasConversion<string>();

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.Property(e => e.CalledAt);

            entity.Property(e => e.ServedAt);

            entity.Property(e => e.CounterId)
                .HasMaxLength(50);

            // Indexes for common queries
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.CustomerType);
        });
    }
}
