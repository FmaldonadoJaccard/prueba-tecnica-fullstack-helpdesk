using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Entities;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Repositories;

public sealed class CommentRepository : ICommentRepository
{
    private readonly HelpdeskDbContext _db;

    public CommentRepository(HelpdeskDbContext db) => _db = db;

    public async Task<IReadOnlyList<Comment>> GetByTicketAsync(long ticketId, CancellationToken ct) =>
        await _db.Comments
            .AsNoTracking()
            .Include(c => c.CreatedByUser)
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .ToListAsync(ct);

    public async Task AddAsync(Comment comment, CancellationToken ct) =>
        await _db.Comments.AddAsync(comment, ct);
}