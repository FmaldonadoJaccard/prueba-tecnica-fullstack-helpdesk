
using Helpdesk.Domain.Enums;
 
namespace Helpdesk.Domain.Rules;
 
/// <summary>
/// se agrega esta clase para centralizar las reglas de los estado de los tickets
/// la regla que se implementa es que un ticket solo puede pasar de un estado a otro según paso a paso
/// </summary>
public static class TicketStatusRules
{
    private static readonly IReadOnlyDictionary<TicketStatus, TicketStatus[]> Allowed =
        new Dictionary<TicketStatus, TicketStatus[]>
        {
            [TicketStatus.Open] = [TicketStatus.InProgress],
            [TicketStatus.InProgress] = [TicketStatus.Open, TicketStatus.Resolved],
            [TicketStatus.Resolved] = [TicketStatus.InProgress, TicketStatus.Closed],
            [TicketStatus.Closed] = []
        };

    public static bool CanTransition(TicketStatus from, TicketStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyCollection<TicketStatus> NextStatuses(TicketStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : [];
}