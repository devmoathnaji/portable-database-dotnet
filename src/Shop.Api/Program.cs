using Shop.Core;
using Shop.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddShopData(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<OrderService>();

var app = builder.Build();
await app.Services.PrepareDatabaseAsync();

var provider = app.Configuration["Database:Provider"] ?? "Postgres";
app.Logger.LogInformation("Shop is running on {Provider}.", provider);

app.MapGet("/", () => $"Shop API. Database in use: {provider}. Try /api/products");

app.MapGet("/api/database", () => new { provider });

app.MapGet("/api/products", async (string? search, IProductRepository products, IProductSearch productSearch) =>
{
    var found = string.IsNullOrWhiteSpace(search) ? await products.ListAsync() : await productSearch.SearchAsync(search);
    return found.Select(p => new { p.Sku, p.Name, p.Price, p.Stock });
});

app.MapPost("/api/orders", async (PlaceOrderRequest request, OrderService orders) =>
{
    try
    {
        var order = await orders.PlaceAsync(request.CustomerName ?? "", request.Items ?? []);
        return Results.Created($"/api/orders/{order.Id}", order);
    }
    catch (StockChangedException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (ShopException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/api/orders/{id:guid}", async (Guid id, IOrderRepository orders) =>
    await orders.FindAsync(id) is { } order ? Results.Ok(order) : Results.NotFound());

app.Run();

record PlaceOrderRequest(string? CustomerName, List<OrderItem>? Items);
