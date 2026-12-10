using Helpdesk.Application.Dtos;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Rules;

namespace Helpdesk.Application.Mapping;
/// <summary>
/// clase para mapeo manual de entidades a dtos, se mapea el ticket a un dto de detalle y el comentario a un dto de comentario
/// </summary>
public static class Mapper
{
    public static TicketDetailDto ToDetail(Ticket t) => new(
        t.Id,
        t.Title,
        t.Description,
        t.Priority.ToString(),
        t.Status.ToString(),
        t.CreatedAt,
        t.UpdatedAt,
        t.CreatedBy,
        t.CreatedByUser?.DisplayName ?? string.Empty,
        TicketStatusRules.NextStatuses(t.Status).Select(s => s.ToString()).ToArray());

    public static CommentDto ToDto(Comment c, string createdByName) => new(
        c.Id, c.TicketId, c.Text, c.CreatedAt, c.CreatedBy, createdByName);
}