using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Domain.Entities;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Repositories;

public sealed class TicketRepository : ITicketRepository
{
    private readonly HelpdeskDbContext _db;

    public TicketRepository(HelpdeskDbContext db) => _db = db;

    public Task<Ticket?> GetByIdAsync(long id, CancellationToken ct) =>
        _db.Tickets.Include(t => t.CreatedByUser).FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<bool> ExistsAsync(long id, CancellationToken ct) =>
        _db.Tickets.AnyAsync(t => t.Id == id, ct);

    public async Task AddAsync(Ticket ticket, CancellationToken ct) =>
        await _db.Tickets.AddAsync(ticket, ct);

    public async Task<PagedResult<TicketListItemDto>> SearchAsync(TicketQuery query, CancellationToken ct)
    {
        IQueryable<Ticket> q = _db.Tickets.AsNoTracking();

        if (query.Status is { } status)
        {
            q = q.Where(t => t.Status == status);
        }

        if (query.Priority is { } priority)
        {
            q = q.Where(t => t.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.ToUpperInvariant();
            q = q.Where(t => t.Title.ToUpper().Contains(term) || t.Description.ToUpper().Contains(term));
        }

        var total = await q.CountAsync(ct);

        IOrderedQueryable<Ticket> ordered = query.SortBy switch
        {
            TicketSortFields.Priority => query.Descending ? q.OrderByDescending(t => t.Priority) : q.OrderBy(t => t.Priority),
            TicketSortFields.Status => query.Descending ? q.OrderByDescending(t => t.Status) : q.OrderBy(t => t.Status),
            TicketSortFields.Title => query.Descending ? q.OrderByDescending(t => t.Title) : q.OrderBy(t => t.Title),
            _ => query.Descending ? q.OrderByDescending(t => t.CreatedAt) : q.OrderBy(t => t.CreatedAt)
        };
        ordered = query.Descending ? ordered.ThenByDescending(t => t.Id) : ordered.ThenBy(t => t.Id);

        var rows = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.Priority,
                t.Status,
                t.CreatedAt,
                CreatedByName = t.CreatedByUser!.DisplayName,
                CommentCount = t.Comments.Count()
            })
            .ToListAsync(ct);

        var items = rows
            .Select(r => new TicketListItemDto(
                r.Id, r.Title, r.Priority.ToString(), r.Status.ToString(),
                r.CreatedAt, r.CreatedByName, r.CommentCount))
            .ToList();

        return new PagedResult<TicketListItemDto>(items, query.Page, query.PageSize, total);
    }    

}