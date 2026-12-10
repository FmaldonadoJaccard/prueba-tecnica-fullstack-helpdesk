using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Entities;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly HelpdeskDbContext _db;

    public UserRepository(HelpdeskDbContext db) => _db = db;

    public Task<User?> GetByIdAsync(long id, CancellationToken ct) =>
        _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct)
    {
        var normalized = email.ToUpperInvariant();
        return _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToUpper() == normalized, ct);
    }
}