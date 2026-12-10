using Helpdesk.Domain.Entities;

namespace Helpdesk.Application.Abstractions;

public interface IPasswordHasher
{
    bool Verify(string password, string passwordHash);
}

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    AccessToken Create(User user);
}

public interface ICurrentUser
{
    long UserId { get; }
}