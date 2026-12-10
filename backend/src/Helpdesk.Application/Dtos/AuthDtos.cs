namespace Helpdesk.Application.Dtos;

public sealed record LoginRequest(string? Email, string? Password);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    long UserId,
    string Email,
    string DisplayName);