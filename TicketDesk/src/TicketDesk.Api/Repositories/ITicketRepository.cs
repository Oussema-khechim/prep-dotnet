using TicketDesk.Api.Models;

namespace TicketDesk.Api.Repositories;

// Convention .NET : les interfaces commencent par "I".
// Task<T> ≈ CompletableFuture<T> ; on l'utilise avec async/await.
public interface ITicketRepository
{
    Task<IReadOnlyList<Ticket>> GetAllAsync(TicketStatus? status = null, string? assignedTo = null);
    Task<Ticket?> GetByIdAsync(int id);
    Task<Ticket> AddAsync(Ticket ticket);
    Task UpdateAsync(Ticket ticket);
    Task<bool> DeleteAsync(int id);
}
