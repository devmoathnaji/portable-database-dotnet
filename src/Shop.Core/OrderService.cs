namespace Shop.Core;

public record OrderItem(string Sku, int Quantity);

public class OrderService(IProductRepository products, IOrderRepository orders, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Order> PlaceAsync(string customerName, IReadOnlyList<OrderItem> items, CancellationToken ct = default)
    {
        var skus = items.Select(item => item.Sku).Distinct().ToList();
        var found = (await products.FindBySkusAsync(skus, ct)).ToDictionary(product => product.Sku);

        var lines = items.Select(item => found.TryGetValue(item.Sku, out var product)
            ? (product, item.Quantity)
            : throw new UnknownProductException(item.Sku));

        var order = Order.Place(customerName, lines, clock.GetUtcNow());
        orders.Add(order);

        // The order and the lower stock are saved together, or not at all.
        await unitOfWork.SaveAsync(ct);
        return order;
    }
}
