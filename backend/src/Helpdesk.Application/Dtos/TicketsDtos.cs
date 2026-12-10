using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Dtos;

public sealed record CreateTicketRequest(string? Title, string? Description, TicketPriority Priority);

public sealed record UpdateTicketRequest(string? Title, string? Description, TicketPriority Priority);

public sealed record ChangeStatusRequest(TicketStatus Status);

public sealed record TicketListItemDto(
    long Id,
    string Title,
    string Priority,
    string Status,
    DateTime CreatedAt,
    string CreatedByName,
    int CommentCount);

public sealed record TicketDetailDto(
    long Id,
    string Title,
    string Description,
    string Priority,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    long CreatedBy,
    string CreatedByName,
    IReadOnlyCollection<string> AllowedNextStatuses);

public static class TicketSortFields
{
    public const string CreatedAt = "createdAt";
    public const string Priority = "priority";
    public const string Status = "status";
    public const string Title = "title";

    public static readonly string[] All = [CreatedAt, Priority, Status, Title];
}

public sealed record TicketQuery(
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 10,
    string SortBy = TicketSortFields.CreatedAt,
    bool Descending = true);