using Helpdesk.Application.Abstractions;

namespace Helpdesk.Infrastructure.Security;

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public bool Verify(string password, string passwordHash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            return false;
        }
    }
}