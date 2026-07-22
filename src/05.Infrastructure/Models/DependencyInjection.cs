using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TodoApi.Application.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace TodoApi.Infrastructure.Models;

public static class DependencyInjection
{
    public static IServiceCollection AddSqlServerPersistenceService(this IServiceCollection services, IConfiguration configuration)
    {
        var migrationsAssembly = typeof(AppDbContext).Assembly.FullName;

        services.AddDbContext<AppDbContext>((sp, options)  =>
        {
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"));

            options.AddInterceptors(
                sp.GetRequiredService<SqlTimingInterceptor>()
            );
        });

        //services.AddScoped<IAppDbContext>(provider => (IAppDbContext)provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IAppDbContext, AppDbContext>();
        services.AddSingleton<SqlTimingInterceptor>();

        return services;
    }
}