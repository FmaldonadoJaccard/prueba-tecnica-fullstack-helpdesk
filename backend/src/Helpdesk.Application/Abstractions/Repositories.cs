using Helpdesk.Application.Dtos;
using Helpdesk.Domain.Entities;

namespace Helpdesk.Application.Abstractions;

public interface ITicketRepository
{
    Task<Ticket?> GetByIdAsync(long id, CancellationToken ct);

    Task<bool> ExistsAsync(long id, CancellationToken ct);

    Task AddAsync(Ticket ticket, CancellationToken ct);

    Task<PagedResult<TicketListItemDto>> SearchAsync(TicketQuery query, CancellationToken ct);
}

public interface ICommentRepository
{
    Task<IReadOnlyList<Comment>> GetByTicketAsync(long ticketId, CancellationToken ct);

    Task AddAsync(Comment comment, CancellationToken ct);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(long id, CancellationToken ct);

    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
}