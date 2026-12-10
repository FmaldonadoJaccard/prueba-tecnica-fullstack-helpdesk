namespace Helpdesk.Application.Dtos;

public sealed record CreateCommentRequest(string? Text);

public sealed record CommentDto(
    long Id,
    long TicketId,
    string Text,
    DateTime CreatedAt,
    long CreatedBy,
    string CreatedByName);