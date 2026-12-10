using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Application.Exceptions;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct);
}

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly ILogger<AuthService> _logger;
    private readonly IValidator<LoginRequest> _validator;

    public AuthService(
        IUserRepository users,
        IPasswordHasher hasher,
        ITokenService tokens,
        ILogger<AuthService> logger,
        IValidator<LoginRequest> validator)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
        _logger = logger;
        _validator = validator;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var clean = request with { Email = request.Email?.Trim() };
        await _validator.ValidateAndThrowAsync(clean, ct);

        var user = await _users.GetByEmailAsync(clean.Email!, ct);

        // Mismo mensaje si el usuario no existe o la clave es incorrecta:
        // no se revela cuál de los dos falló.
        if (user is null || !_hasher.Verify(clean.Password!, user.PasswordHash))
        {
            _logger.LogWarning("Intento de login fallido para {Email}", clean.Email);
            throw new UnauthorizedException("Credenciales inválidas.");
        }

        var token = _tokens.Create(user);
        _logger.LogInformation("Login correcto del usuario {UserId}", user.Id);

        return new LoginResponse(token.Token, token.ExpiresAtUtc, user.Id, user.Email, user.DisplayName);
    }
}