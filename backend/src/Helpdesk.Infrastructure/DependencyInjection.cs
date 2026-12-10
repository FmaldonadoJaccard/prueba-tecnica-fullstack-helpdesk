using Helpdesk.Application.Abstractions;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Repositories;
using Helpdesk.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Infrastructure;
/// <summary>
/// mantiene la regla de capas, asociamos que interfaz va al repositorio correspondiente, y que implementacion de seguridad se va a usar
/// ademas se asocia la cadena de conexion a la base de datos
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Oracle")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Oracle'.");

        services.AddDbContext<HelpdeskDbContext>(options =>
            options.UseOracle(connectionString, o => o.UseOracleSQLCompatibility(OracleSQLCompatibility.DatabaseVersion19)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<HelpdeskDbContext>());
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        return services;
    }
}