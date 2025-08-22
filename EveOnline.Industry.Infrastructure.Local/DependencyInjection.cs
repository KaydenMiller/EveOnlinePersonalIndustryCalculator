using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EveOnline.Industry.Infrastructure.Local;

public static class DependencyInjection
{
    public static IServiceCollection AddLocalDatabase(this IServiceCollection services, string dbFilePath)
    {
        services.AddDbContext<LocalDbContext>(options =>
        {
            options.UseSqlite($"Filename={dbFilePath}", x =>
            {
                x.UseNodaTime();
                x.MigrationsAssembly(typeof(EveOnline.Industry.Infrastructure.Local.DependencyInjection).Assembly.GetName()
                    .Name);
            });
        });

        return services;
    }
}