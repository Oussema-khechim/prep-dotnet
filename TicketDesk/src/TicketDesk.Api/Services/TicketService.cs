using TicketDesk.Api.Dtos;
using TicketDesk.Api.Exceptions;
using TicketDesk.Api.Models;
using TicketDesk.Api.Repositories;

namespace TicketDesk.Api.Services;

public interface ITicketService
{
    Task<IReadOnlyList<TicketResponse>> ListAsync(TicketStatus? status, string? assignedTo);
    Task<TicketResponse> GetAsync(int id);
    Task<TicketResponse> CreateAsync(CreateTicketRequest request);
    Task<TicketResponse> AssignAsync(int id, string technician);
    Task<TicketResponse> ChangeStatusAsync(int id, TicketStatus newStatus);
    Task DeleteAsync(int id);
    Task<TicketStats> GetStatsAsync();
}

// ≈ @Service. "Primary constructor" (C# 12) : le paramètre "repo" est injecté
// et utilisable partout dans la classe (≈ constructeur + champ final avec @RequiredArgsConstructor).
public class TicketService(ITicketRepository repo, ILogger<TicketService> logger) : ITicketService
{
    public async Task<IReadOnlyList<TicketResponse>> ListAsync(TicketStatus? status, string? assignedTo)
    {
        var tickets = await repo.GetAllAsync(status, assignedTo);   // "var" ≈ var Java 10
        return tickets.Select(TicketResponse.From).ToList();       // method group ≈ TicketResponse::from
    }

    public async Task<TicketResponse> GetAsync(int id) =>
        TicketResponse.From(await LoadOrThrowAsync(id));

    public async Task<TicketResponse> CreateAsync(CreateTicketRequest request)
    {
        // Initialiseur d'objet ≈ builder Lombok
        var ticket = new Ticket
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority
        };

        await repo.AddAsync(ticket);
        // Logging structuré : {TicketId} devient un champ, pas juste du texte (≈ SLF4J "{}")
        logger.LogInformation("Ticket {TicketId} créé avec priorité {Priority}", ticket.Id, ticket.Priority);
        return TicketResponse.From(ticket);
    }

    public async Task<TicketResponse> AssignAsync(int id, string technician)
    {
        var ticket = await LoadOrThrowAsync(id);

        if (ticket.Status == TicketStatus.Closed)
            throw new BusinessRuleException("Impossible d'assigner un ticket fermé.");

        ticket.AssignedTo = technician;
        if (ticket.Status == TicketStatus.Open)
            ticket.Status = TicketStatus.InProgress;

        await repo.UpdateAsync(ticket);
        return TicketResponse.From(ticket);
    }

    public async Task<TicketResponse> ChangeStatusAsync(int id, TicketStatus newStatus)
    {
        var ticket = await LoadOrThrowAsync(id);

        // switch expression + pattern matching sur tuple (≈ switch Java 21 avec patterns)
        var allowed = (ticket.Status, newStatus) switch
        {
            (TicketStatus.Open, TicketStatus.InProgress) => true,
            (TicketStatus.InProgress, TicketStatus.Resolved) => true,
            (TicketStatus.Resolved, TicketStatus.Closed) => true,
            (TicketStatus.Resolved, TicketStatus.InProgress) => true,   // réouverture
            _ => false                                                   // ≈ default
        };

        if (!allowed)
            throw new BusinessRuleException($"Transition {ticket.Status} → {newStatus} interdite.");  // interpolation $"..."

        if (newStatus == TicketStatus.Resolved && ticket.AssignedTo is null)
            throw new BusinessRuleException("Un ticket doit être assigné avant d'être résolu.");

        ticket.Status = newStatus;
        ticket.ResolvedAt = newStatus is TicketStatus.Resolved or TicketStatus.Closed
            ? ticket.ResolvedAt ?? DateTime.UtcNow    // ?? ≈ Optional.orElse / Objects.requireNonNullElse
            : null;

        await repo.UpdateAsync(ticket);
        return TicketResponse.From(ticket);
    }

    public async Task DeleteAsync(int id)
    {
        if (!await repo.DeleteAsync(id))
            throw new NotFoundException($"Ticket {id} introuvable.");
    }

    public async Task<TicketStats> GetStatsAsync()
    {
        var all = await repo.GetAllAsync();

        // GroupBy + ToDictionary ≈ Collectors.groupingBy(..., Collectors.counting())
        var byStatus = all
            .GroupBy(t => t.Status.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        return new TicketStats(all.Count, byStatus, all.Count(t => t.IsOverdue));
    }

    private async Task<Ticket> LoadOrThrowAsync(int id) =>
        await repo.GetByIdAsync(id) ?? throw new NotFoundException($"Ticket {id} introuvable.");
}
