namespace Shop.Core;

// These interfaces are the only door to the data.
// The rest of the code asks them for what it needs and never knows which database answers.

public interface IProductRepository
{
    void Add(Product product);
    Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Product>> FindBySkusAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default);
}

public interface IOrderRepository
{
    void Add(Order order);
    Task<Order?> FindAsync(Guid id, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    /// <summary>Saves everything changed so far, all or nothing. Throws <see cref="StockChangedException"/> if someone else got there first.</summary>
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>
/// Search by name, ignoring upper and lower case. Databases do this differently,
/// so this is the one place where each database gets its own code.
/// </summary>
public interface IProductSearch
{
    Task<IReadOnlyList<Product>> SearchAsync(string text, CancellationToken ct = default);
}
