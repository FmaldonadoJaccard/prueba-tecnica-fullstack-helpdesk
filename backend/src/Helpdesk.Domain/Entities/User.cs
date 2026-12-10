namespace Helpdesk.Domain.Entities;

public class User
{
    // Constructor sin parámetros: lo usa EF Core al leer de la base de datos.
    protected User()
    {
    }

    public User(string email, string displayName, string passwordHash, DateTime createdAtUtc)
    {
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        CreatedAt = createdAtUtc;
    }

    public long Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>Hash bcrypt. este se encripta para almacenamiento seguro.</summary>
    public string PasswordHash { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
}