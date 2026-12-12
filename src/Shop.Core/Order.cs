namespace Shop.Core;

public class Order
{
    /// <summary>The business rule: an order of 100 or more gets 10% off.</summary>
    public const decimal DiscountFrom = 100m;
    public const decimal DiscountRate = 0.10m;

    private Order() { }   // for the data layer

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string CustomerName { get; private set; } = "";
    public DateTimeOffset PlacedAt { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Total { get; private set; }
    public List<OrderLine> Lines { get; private set; } = [];

    /// <summary>Takes the stock, copies the prices and works out the total. All of it in plain C#.</summary>
    public static Order Place(string customerName, IEnumerable<(Product Product, int Quantity)> items, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(customerName)) throw new ShopException("Customer name is required.");

        var order = new Order { CustomerName = customerName.Trim(), PlacedAt = now };
        foreach (var (product, quantity) in items)
        {
            product.Reserve(quantity);
            order.Lines.Add(new OrderLine(product.Sku, product.Name, product.Price, quantity));
        }

        if (order.Lines.Count == 0) throw new ShopException("An order needs at least one item.");

        order.Subtotal = order.Lines.Sum(line => line.LineTotal);
        order.Discount = order.Subtotal >= DiscountFrom
            ? Math.Round(order.Subtotal * DiscountRate, 2, MidpointRounding.AwayFromZero)
            : 0m;
        order.Total = order.Subtotal - order.Discount;
        return order;
    }
}

public class OrderLine
{
    private OrderLine() { }   // for the data layer

    public OrderLine(string sku, string name, decimal unitPrice, int quantity)
    {
        Sku = sku;
        Name = name;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = unitPrice * quantity;
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string Sku { get; private set; } = "";
    public string Name { get; private set; } = "";
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
}
