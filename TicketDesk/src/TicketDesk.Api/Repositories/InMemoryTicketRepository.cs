using System.Collections.Concurrent;
using TicketDesk.Api.Models;

namespace TicketDesk.Api.Repositories;

// Implémentation en mémoire, sans base de données : pratique pour les tests
// et pour démarrer vite. ConcurrentDictionary ≈ ConcurrentHashMap.
public class InMemoryTicketRepository : ITicketRepository
{
    private readonly ConcurrentDictionary<int, Ticket> _store = new();   // readonly ≈ final
    private int _nextId;

    public Task<IReadOnlyList<Ticket>> GetAllAsync(TicketStatus? status = null, string? assignedTo = null)
    {
        // LINQ sur une collection en mémoire ≈ Stream API (filter → Where, map → Select, sorted → OrderBy)
        IReadOnlyList<Ticket> result = _store.Values
            .Where(t => status is null || t.Status == status)
            .Where(t => string.IsNullOrWhiteSpace(assignedTo) || t.AssignedTo == assignedTo)
            .OrderByDescending(t => t.Id)
            .ToList();

        return Task.FromResult(result);   // ≈ CompletableFuture.completedFuture(...)
    }

    public Task<Ticket?> GetByIdAsync(int id) =>
        Task.FromResult(_store.TryGetValue(id, out var t) ? t : null);   // "out" : paramètre de sortie

    public Task<Ticket> AddAsync(Ticket ticket)
    {
        ticket.Id = Interlocked.Increment(ref _nextId);   // ≈ AtomicInteger.incrementAndGet()
        _store[ticket.Id] = ticket;
        return Task.FromResult(ticket);
    }

    public Task UpdateAsync(Ticket ticket)
    {
        _store[ticket.Id] = ticket;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(int id) => Task.FromResult(_store.TryRemove(id, out _));
}
