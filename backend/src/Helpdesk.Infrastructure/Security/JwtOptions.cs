namespace Helpdesk.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Helpdesk.Api";
    public string Audience { get; set; } = "Helpdesk.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpiresMinutes { get; set; } = 60;
}