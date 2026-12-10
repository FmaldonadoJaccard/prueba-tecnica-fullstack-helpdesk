namespace Helpdesk.Application.Exceptions;

/// <summary>Credenciales inválidas. La API la traduce a 401.</summary>
public sealed class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message)
    {
    }                                                                                             
}