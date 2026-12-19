using Inventory.Application.Common.Interfaces;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

/// <summary>
/// Keeps Program.cs small - the API just calls AddInfrastructure() and doesn't need
/// to know anything about SQL Server or EF.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing in appsettings.");

        services.AddDbContext<InventoryDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(InventoryDbContext).Assembly.FullName));

            // EF complains that order lines / stock movements point at Product which has a soft-delete filter.
            // That's on purpose - when loading old orders we call IgnoreQueryFilters() in the repositories
            // so lines for deleted products still show up. No need to spam the logs with it.
            options.ConfigureWarnings(w =>
                w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
        });

        // scoped = one instance per HTTP request, so every repo in a request shares the same DbContext
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
