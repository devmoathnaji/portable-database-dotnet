namespace Shop.Core;

public class Product
{
    private Product() { }   // for the data layer

    public Product(string sku, string name, decimal price, int stock)
    {
        Sku = sku;
        Name = name;
        Price = price;
        Stock = stock;
    }

    /// <summary>The app makes the id, not the database. Identity columns and sequences differ between databases.</summary>
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string Sku { get; private set; } = "";
    public string Name { get; private set; } = "";
    public decimal Price { get; private set; }
    public int Stock { get; private set; }

    /// <summary>
    /// Goes up by one on every stock change. When two buyers change the same product at the same moment,
    /// the second save sees that the number moved and is refused. It works the same on every database.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>The rule "you cannot sell what you do not have" lives here, in code. Not in a trigger.</summary>
    public void Reserve(int quantity)
    {
        if (quantity <= 0) throw new ShopException("Quantity must be at least 1.");
        if (quantity > Stock) throw new OutOfStockException(Sku, Stock, quantity);
        Stock -= quantity;
        Version++;
    }
}
