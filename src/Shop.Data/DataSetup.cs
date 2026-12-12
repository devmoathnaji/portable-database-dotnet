using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Core;
using Shop.Data.Vendor;

namespace Shop.Data;

public static class DataSetup
{
    /// <summary>
    /// The whole choice of database is in this one method.
    /// Setting "Database:Provider" to "Postgres" or "SqlServer" is all it takes to switch.
    /// </summary>
    public static IServiceCollection AddShopData(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Database:Provider"] ?? "Postgres";
        var connection = config.GetConnectionString(provider)
            ?? throw new InvalidOperationException($"Connection string '{provider}' is missing.");

        switch (provider)
        {
            case "Postgres":
                services.AddDbContext<ShopDbContext>(options => options.UseNpgsql(connection));
                services.AddScoped<IProductSearch, PostgresProductSearch>();
                break;
            case "SqlServer":
                services.AddDbContext<ShopDbContext>(options => options.UseSqlServer(connection));
                services.AddScoped<IProductSearch, SqlServerProductSearch>();
                break;
            default:
                throw new InvalidOperationException($"Unknown database provider '{provider}'. Use Postgres or SqlServer.");
        }

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }

    /// <summary>Creates the tables if they are missing and adds a few products to an empty shop.</summary>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, bool withSampleProducts = true)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (!withSampleProducts || await db.Products.AnyAsync()) return;

        db.Products.AddRange(
            new Product("LAP-15", "Laptop Pro 15", 899.00m, 5),
            new Product("MOU-01", "Wireless Mouse", 19.99m, 40),
            new Product("KEY-02", "Mechanical Keyboard", 64.50m, 12),
            new Product("CAB-03", "USB-C Cable", 7.25m, 100),
            new Product("MON-27", "Monitor 27 inch", 249.00m, 1));
        await db.SaveChangesAsync();
    }
}
