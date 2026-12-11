using System.Security.Claims;
using Helpdesk.Application.Abstractions;

namespace Helpdesk.Api.Security;

/// <summary>
///  agrega httpCurrentUser para acceder al usuario autenticado en el contexto de la petición HTTP.
/// </summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public long UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirstValue("sub");

            if (!long.TryParse(value, out var id))
            {
                throw new InvalidOperationException("No hay un usuario autenticado en la petición actual.");
            }

            return id;
        }
    }
}