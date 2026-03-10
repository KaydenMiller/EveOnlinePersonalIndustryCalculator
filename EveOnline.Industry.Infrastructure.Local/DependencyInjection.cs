using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Industry.Infrastructure.Local;

public static class DependencyInjection
{
    /// <summary>
    /// Key used to register the local DB connection string for Dapper read connections.
    /// </summary>
    public const string LocalDbConnectionStringKey = "LocalDbConnectionString";

    public static IServiceCollection AddLocalDatabase(this IServiceCollection services, string dbFilePath)
    {
        var connectionString = $"Filename={dbFilePath}";

        services.AddDbContext<LocalDbContext>(options =>
        {
            options.UseSqlite(connectionString, x =>
            {
                x.UseNodaTime();
                x.MigrationsAssembly(typeof(EveOnline.Industry.Infrastructure.Local.DependencyInjection).Assembly.GetName()
                    .Name);
            });
        });

        // Register connection string for Dapper read connections
        services.AddSingleton(new LocalDbConnectionString(connectionString));

        return services;
    }
}

/// <summary>
/// Wrapper so the local DB connection string can be injected into repositories for Dapper reads.
/// </summary>
public sealed record LocalDbConnectionString(string Value);