using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;
using Helpdesk.Domain.Rules;

namespace Helpdesk.Domain.Entities;

public class Ticket
{
    private readonly List<Comment> _comments = new();

    protected Ticket()
    {
    }

    public static Ticket Create(
        string title,
        string description,
        TicketPriority priority,
        long createdBy,
        DateTime nowUtc) => new()
    {
        Title = title,
        Description = description,
        Priority = priority,
        Status = TicketStatus.Open,
        CreatedBy = createdBy,
        CreatedAt = nowUtc
    };

    public long Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public long CreatedBy { get; private set; }

    public User? CreatedByUser { get; private set; }
    public IReadOnlyCollection<Comment> Comments => _comments;

    /// <summary>Actualiza los campos principales. Un ticket cerrado no se puede editar.</summary>
    public void Update(string title, string description, TicketPriority priority, DateTime nowUtc)
    {
        if (Status == TicketStatus.Closed)
        {
            throw new DomainException("No se puede modificar un ticket cerrado.");
        }

        Title = title;
        Description = description;
        Priority = priority;
        UpdatedAt = nowUtc;
    }

    /// <summary>Cambia el estado respetando el flujo definido en <see cref="TicketStatusRules"/>.</summary>
    public void ChangeStatus(TicketStatus newStatus, DateTime nowUtc)
    {
        if (!TicketStatusRules.CanTransition(Status, newStatus))
        {
            throw new InvalidStatusTransitionException(Status, newStatus);
        }

        Status = newStatus;
        UpdatedAt = nowUtc;
    }
}