using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpressBooks.Infrastructure;

/// <summary>
/// Provider-specific registration helpers for the ExpressBooksDbContext.
/// </summary>
public static class ExpressBooksDbContextRegistration
{
    public static IServiceCollection AddExpressBooksSqlite(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ExpressBooksDbContext>(options => options.UseSqlite(connectionString));
        return services;
    }

    public static IServiceCollection AddExpressBooksSqlServer(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ExpressBooksDbContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}

