using Microsoft.Extensions.DependencyInjection;
using Shop.Core;

namespace Shop.Tests;

/// <summary>
/// What the shop must do, whatever database is under it.
/// These tests are written once. The two small classes at the bottom run them on each database.
/// </summary>
public abstract class ShopContract(DatabaseFixture database)
{
    [Fact]
    public async Task An_order_is_saved_with_its_lines_and_total()
    {
        var mouse = await AddProduct("Wireless Mouse", price: 19.99m, stock: 10);

        var placed = await PlaceOrder("Sara", (mouse, 3));
        var saved = await LoadOrder(placed.Id);

        Assert.NotNull(saved);
        Assert.Equal("Sara", saved.CustomerName);
        var line = Assert.Single(saved.Lines);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(59.97m, saved.Total);
    }

    [Fact]
    public async Task Money_keeps_its_cents_exactly()
    {
        var cable = await AddProduct("USB-C Cable", price: 0.10m, stock: 10);

        var placed = await PlaceOrder("Omar", (cable, 3));
        var saved = await LoadOrder(placed.Id);

        // 0.1 + 0.1 + 0.1 is not exactly 0.3 with ordinary floating point numbers. It must be here.
        Assert.Equal(0.30m, saved!.Total);
    }

    [Fact]
    public async Task An_order_of_100_or_more_gets_ten_percent_off()
    {
        var keyboard = await AddProduct("Mechanical Keyboard", price: 64.50m, stock: 10);

        var placed = await PlaceOrder("Lina", (keyboard, 2));
        var saved = await LoadOrder(placed.Id);

        Assert.Equal(129.00m, saved!.Subtotal);
        Assert.Equal(12.90m, saved.Discount);
        Assert.Equal(116.10m, saved.Total);
    }

    [Fact]
    public async Task Placing_an_order_lowers_the_stock()
    {
        var mouse = await AddProduct("Wireless Mouse", price: 19.99m, stock: 10);

        await PlaceOrder("Sara", (mouse, 4));

        Assert.Equal(6, await StockOf(mouse));
    }

    [Fact]
    public async Task An_order_for_more_than_the_stock_is_refused_and_nothing_changes()
    {
        var monitor = await AddProduct("Monitor 27 inch", price: 249.00m, stock: 2);
        var cable = await AddProduct("USB-C Cable", price: 7.25m, stock: 50);

        // The cable part is fine, the monitor part is not. The whole order must fail, cable stock included.
        await Assert.ThrowsAsync<OutOfStockException>(() => PlaceOrder("Omar", (cable, 5), (monitor, 3)));

        Assert.Equal(2, await StockOf(monitor));
        Assert.Equal(50, await StockOf(cable));
    }

    [Fact]
    public async Task An_unknown_product_is_refused()
    {
        await Assert.ThrowsAsync<UnknownProductException>(() => PlaceOrder("Lina", ("NO-SUCH-SKU", 1)));
    }

    [Fact]
    public async Task Two_buyers_of_the_last_item_cannot_both_win()
    {
        var monitor = await AddProduct("Monitor 27 inch", price: 249.00m, stock: 1);

        // Two buyers, each with their own connection. Both read "1 in stock" before either one saves.
        using var first = database.NewScope();
        using var second = database.NewScope();
        var firstProduct = (await Products(first).FindBySkusAsync([monitor])).Single();
        var secondProduct = (await Products(second).FindBySkusAsync([monitor])).Single();

        firstProduct.Reserve(1);
        secondProduct.Reserve(1);

        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveAsync();
        await Assert.ThrowsAsync<StockChangedException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveAsync());

        Assert.Equal(0, await StockOf(monitor));
    }

    [Fact]
    public async Task Search_ignores_upper_and_lower_case()
    {
        var word = "Zeta" + Guid.NewGuid().ToString("N")[..8];
        await AddProduct($"{word} Laptop Pro", price: 899m, stock: 1);

        using var scope = database.NewScope();
        var search = scope.ServiceProvider.GetRequiredService<IProductSearch>();

        Assert.Single(await search.SearchAsync(word.ToLowerInvariant()));
        Assert.Single(await search.SearchAsync(word.ToUpperInvariant()));
    }

    [Fact]
    public async Task Search_treats_the_percent_sign_as_plain_text()
    {
        var word = "Sale" + Guid.NewGuid().ToString("N")[..8];
        await AddProduct($"{word} 50% off bundle", price: 10m, stock: 1);
        await AddProduct($"{word} 500 pack", price: 10m, stock: 1);

        using var scope = database.NewScope();
        var found = await scope.ServiceProvider.GetRequiredService<IProductSearch>().SearchAsync($"{word} 50%");

        Assert.Equal($"{word} 50% off bundle", Assert.Single(found).Name);
    }

    [Fact]
    public async Task The_order_time_comes_back_as_the_same_moment()
    {
        var mouse = await AddProduct("Wireless Mouse", price: 19.99m, stock: 10);

        var placed = await PlaceOrder("Sara", (mouse, 1));
        var saved = await LoadOrder(placed.Id);

        // Databases keep time with different precision, so we allow one millisecond.
        Assert.Equal(placed.PlacedAt.UtcDateTime, saved!.PlacedAt.UtcDateTime, TimeSpan.FromMilliseconds(1));
    }

    // ---- helpers ----

    private static IProductRepository Products(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IProductRepository>();

    /// <summary>Adds a product with a SKU no other test uses, so tests cannot disturb each other.</summary>
    private async Task<string> AddProduct(string name, decimal price, int stock)
    {
        var sku = "T-" + Guid.NewGuid().ToString("N")[..12];
        using var scope = database.NewScope();
        Products(scope).Add(new Product(sku, name, price, stock));
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveAsync();
        return sku;
    }

    private async Task<Order> PlaceOrder(string customer, params (string Sku, int Quantity)[] items)
    {
        using var scope = database.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<OrderService>();
        return await service.PlaceAsync(customer, [.. items.Select(item => new OrderItem(item.Sku, item.Quantity))]);
    }

    private async Task<Order?> LoadOrder(Guid id)
    {
        using var scope = database.NewScope();
        return await scope.ServiceProvider.GetRequiredService<IOrderRepository>().FindAsync(id);
    }

    private async Task<int> StockOf(string sku)
    {
        using var scope = database.NewScope();
        return (await Products(scope).FindBySkusAsync([sku])).Single().Stock;
    }
}

public class On_PostgreSQL(PostgresFixture database) : ShopContract(database), IClassFixture<PostgresFixture>;

public class On_SQL_Server(SqlServerFixture database) : ShopContract(database), IClassFixture<SqlServerFixture>;
