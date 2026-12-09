namespace TicketDesk.Api.Models; // ≈ package (syntaxe "file-scoped", C# 10+)

// Les enums C# sont des entiers nommés (pas des classes comme en Java).
public enum Priority { Low, Medium, High, Critical }

public enum TicketStatus { Open, InProgress, Resolved, Closed }

// ≈ @Entity JPA. EF Core repère la clé par convention : propriété "Id".
public class Ticket
{
    // Propriétés auto : remplacent champ privé + getter/setter (≈ Lombok @Getter @Setter)
    public int Id { get; set; }

    // "required" (C# 11) : doit être initialisé à la création de l'objet
    public required string Title { get; set; }

    public string? Description { get; set; }   // "?" = nullable (≈ @Nullable / Optional)

    public Priority Priority { get; set; } = Priority.Medium;   // valeur par défaut

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public string? AssignedTo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;  // ≈ Instant.now()

    public DateTime? ResolvedAt { get; set; }

    // Propriété calculée en lecture seule (expression-bodied member)
    public bool IsOverdue => Status is TicketStatus.Open or TicketStatus.InProgress
                             && Priority >= Priority.High
                             && DateTime.UtcNow - CreatedAt > TimeSpan.FromHours(24);
}
