using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Application.Exceptions;
using Helpdesk.Application.Services;
using Helpdesk.Application.Validators;
using Helpdesk.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Helpdesk.Tests.Services;

public class AuthServiceTests
{
    private const string Email = "felipe.maldonado@empresa.cl";

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _users,
            _hasher,
            _tokens,
            NullLogger<AuthService>.Instance,
            new LoginRequestValidator());
    }

    private static User NewUser() =>
        new(Email, "Felipe Maldonado", "hash-bcrypt", DateTime.UtcNow);

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAndUserData()
    {
        var user = NewUser();
        var expires = new DateTime(2026, 12, 1, 13, 0, 0, DateTimeKind.Utc);
        _users.GetByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify("Demo123!", "hash-bcrypt").Returns(true);
        _tokens.Create(Arg.Any<User>()).Returns(new AccessToken("jwt-falso", expires));

        var result = await _sut.LoginAsync(new LoginRequest(Email, "Demo123!"), CancellationToken.None);

        Assert.Equal("jwt-falso", result.AccessToken);
        Assert.Equal(expires, result.ExpiresAtUtc);
        Assert.Equal(Email, result.Email);
        Assert.Equal("Felipe Maldonado", result.DisplayName);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorizedAndCreatesNoToken()
    {
        _users.GetByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(NewUser());
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest(Email, "mala"), CancellationToken.None));

        Assert.Equal("Credenciales inválidas.", ex.Message);
        _tokens.DidNotReceive().Create(Arg.Any<User>());
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ThrowsSameErrorAndNeverChecksPassword()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(
            () => _sut.LoginAsync(new LoginRequest("nadie@empresa.cl", "Demo123!"), CancellationToken.None));

        Assert.Equal("Credenciales inválidas.", ex.Message);
        _hasher.DidNotReceive().Verify(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Login_WithInvalidEmailFormat_ThrowsValidationAndDoesNotQueryUsers()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.LoginAsync(new LoginRequest("no-es-email", "x"), CancellationToken.None));

        await _users.DidNotReceive().GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_TrimsEmailBeforeLookup()
    {
        _users.GetByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(NewUser());
        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _tokens.Create(Arg.Any<User>()).Returns(new AccessToken("jwt-falso", DateTime.UtcNow));

        await _sut.LoginAsync(new LoginRequest("  " + Email + "  ", "Demo123!"), CancellationToken.None);

        await _users.Received(1).GetByEmailAsync(Email, Arg.Any<CancellationToken>());
    }
}