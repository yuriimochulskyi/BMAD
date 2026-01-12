using EventHub.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Data.DbContext;

/// <summary>
/// Entity Framework Core database context for the Event Hub application.
/// </summary>
public class EventHubDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public DbSet<Event> Events { get; set; } = null!;

    public EventHubDbContext(DbContextOptions<EventHubDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.UserId)
                .IsRequired()
                .HasMaxLength(256);
            
            entity.Property(e => e.Description)
                .IsRequired()
                .HasMaxLength(1024);
            
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            // Indexes for efficient querying as per requirements
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => new { e.UserId, e.Type, e.CreatedAt })
                .HasDatabaseName("IX_Events_UserId_Type_CreatedAt");
        });
    }
}
