using System.ComponentModel.DataAnnotations;
using TicketDesk.Api.Models;

namespace TicketDesk.Api.Dtos;

// "record" ≈ record Java 16+ : immuable, equals/hashCode/ToString générés.
// Les attributs [Required], [StringLength] ≈ Bean Validation (@NotBlank, @Size).
// Avec [ApiController], la validation est automatique (≈ @Valid) → 400 si invalide.

public record CreateTicketRequest(
    [Required, StringLength(120, MinimumLength = 3)] string Title,
    string? Description,
    Priority Priority = Priority.Medium);

public record AssignTicketRequest([Required] string Technician);

public record UpdateStatusRequest(TicketStatus Status);

public record TicketResponse(
    int Id,
    string Title,
    string? Description,
    string Priority,
    string Status,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    bool IsOverdue)
{
    // Méthode de mapping statique (≈ un MapStruct fait à la main)
    public static TicketResponse From(Ticket t) => new(
        t.Id, t.Title, t.Description,
        t.Priority.ToString(), t.Status.ToString(),
        t.AssignedTo, t.CreatedAt, t.ResolvedAt, t.IsOverdue);
}

public record TicketStats(int Total, IReadOnlyDictionary<string, int> ByStatus, int Overdue);
