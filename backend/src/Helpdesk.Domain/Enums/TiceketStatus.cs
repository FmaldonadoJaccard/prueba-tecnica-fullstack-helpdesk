namespace Helpdesk.Domain.Enums;
 
/// <summary>
/// Los valores numéricos coinciden con TICKET_STATUSES.TS_ID en la base de datos.
/// El orden sigue el flujo: Open -> InProgress -> Resolved -> Closed.
/// </summary>
public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}
