using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SupportTickets.Application;

namespace SupportTickets.Infrastructure;

public static class DependencyInjection
{
    public const string SqlServer = "sqlserver";
    public const string Sqlite = "sqlite";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"]?.Trim().ToLowerInvariant() ?? SqlServer;
        var connectionString = configuration.GetConnectionString("Tickets")
            ?? throw new InvalidOperationException("ConnectionStrings:Tickets must be configured.");

        services.AddDbContext<TicketsDbContext>(options =>
        {
            switch (provider)
            {
                case SqlServer:
                    options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(TicketsDbContext).Assembly.FullName));
                    break;
                case Sqlite:
                    options.UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly(typeof(TicketsDbContext).Assembly.FullName));
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Unsupported database provider '{provider}'. Use 'SqlServer' or 'Sqlite'.");
            }
        });
        services.AddScoped<ITicketRepository, TicketRepository>();
        return services;
    }
}
