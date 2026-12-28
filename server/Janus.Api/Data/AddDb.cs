using Janus.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api.Data;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Rsvp> Rsvps => Set<Rsvp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Creates an index on creation, ensures that no duplicate RSVPs can be submitted.
        modelBuilder.Entity<Rsvp>()
            .HasIndex(r => new { r.EventId, r.SessionTokenHash })
            .IsUnique();

        // Rather than mapping our status enum using numbers (i.e., 0, 1, 2), maps it according to the property name (I.e., Going = "Going").
        modelBuilder.Entity<Rsvp>()
            .Property(r => r.Status)
            .HasConversion<string>();
    }
}