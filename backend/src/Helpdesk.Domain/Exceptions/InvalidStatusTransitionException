using Helpdesk.Domain.Enums;

namespace Helpdesk.Domain.Exceptions;

public sealed class InvalidStatusTransitionException : DomainException
{
    public TicketStatus From { get; }
    public TicketStatus To { get; }

    public InvalidStatusTransitionException(TicketStatus from, TicketStatus to)
        : base($"No se puede cambiar el estado de '{from}' a '{to}'.")
    {
        From = from;
        To = to;
    }
}