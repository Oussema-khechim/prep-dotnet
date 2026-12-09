using Microsoft.EntityFrameworkCore;
using TicketDesk.Api.Data;
using TicketDesk.Api.Models;

namespace TicketDesk.Api.Repositories;

// Implémentation EF Core (≈ un JpaRepository écrit à la main).
// IQueryable + LINQ ≈ Criteria API / Specification : la requête SQL n'est
// construite et exécutée qu'au ToListAsync() (exécution différée).
public class EfTicketRepository(AppDbContext db) : ITicketRepository
{
    public async Task<IReadOnlyList<Ticket>> GetAllAsync(TicketStatus? status = null, string? assignedTo = null)
    {
        IQueryable<Ticket> query = db.Tickets.AsNoTracking();   // lecture seule, plus rapide

        if (status is not null)
            query = query.Where(t => t.Status == status);
        if (!string.IsNullOrWhiteSpace(assignedTo))
            query = query.Where(t => t.AssignedTo == assignedTo);

        return await query.OrderByDescending(t => t.Id).ToListAsync();
    }

    public Task<Ticket?> GetByIdAsync(int id) => db.Tickets.FindAsync(id).AsTask();

    public async Task<Ticket> AddAsync(Ticket ticket)
    {
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();   // ≈ flush/commit ; l'Id est renseigné ensuite
        return ticket;
    }

    public async Task UpdateAsync(Ticket ticket)
    {
        db.Tickets.Update(ticket);
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var ticket = await db.Tickets.FindAsync(id);
        if (ticket is null) return false;
        db.Tickets.Remove(ticket);
        await db.SaveChangesAsync();
        return true;
    }
}
