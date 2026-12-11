using Helpdesk.Application.Dtos;
using Helpdesk.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>
    /// Inicia sesión y entrega un token JWT.
    /// </summary>
    /// <param name="request">Email y contraseña del usuario.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="200">Login correcto: devuelve el token y los datos del usuario.</response>
    /// <response code="400">El email o la contraseña no cumplen el formato.</response>
    /// <response code="401">Credenciales inválidas.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var response = await _auth.LoginAsync(request, ct);
        return Ok(response);
    }
}