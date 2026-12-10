namespace Helpdesk.Application.Exceptions;

/// <summary>el id no existe. La API la traduce a 404.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, object id)
        : base($"{resource} con id '{id}' no fue encontrado.")
    {
    }
}