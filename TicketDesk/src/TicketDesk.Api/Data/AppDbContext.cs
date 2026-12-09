using Microsoft.EntityFrameworkCore;
using TicketDesk.Api.Models;

namespace TicketDesk.Api.Data;

// ≈ EntityManager / persistence unit JPA. Un DbSet<T> ≈ une table / un repository générique.
// Le constructeur reçoit ses options par injection (configurées dans Program.cs).
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();

    // ≈ annotations JPA (@Column, @Enumerated...) mais en "fluent API"
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(120).IsRequired();
            e.Property(t => t.Priority).HasConversion<string>();   // ≈ @Enumerated(EnumType.STRING)
            e.Property(t => t.Status).HasConversion<string>();
            e.Ignore(t => t.IsOverdue);                              // ≈ @Transient
        });
    }
}
