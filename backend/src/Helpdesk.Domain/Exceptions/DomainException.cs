namespace Helpdesk.Domain.Exceptions;

/// <summary>
/// Violación de una regla de negocio. La API la traduce a 409 (Conflict).
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}