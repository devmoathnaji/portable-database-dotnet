using Microsoft.EntityFrameworkCore;
using Shop.Core;

namespace Shop.Data;

public class ProductRepository(ShopDbContext db) : IProductRepository
{
    public void Add(Product product) => db.Products.Add(product);

    public async Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default) =>
        await db.Products.OrderBy(p => p.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> FindBySkusAsync(IReadOnlyCollection<string> skus, CancellationToken ct = default) =>
        await db.Products.Where(p => skus.Contains(p.Sku)).ToListAsync(ct);
}

public class OrderRepository(ShopDbContext db) : IOrderRepository
{
    public void Add(Order order) => db.Orders.Add(order);

    public Task<Order?> FindAsync(Guid id, CancellationToken ct = default) =>
        db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct);
}

public class UnitOfWork(ShopDbContext db) : IUnitOfWork
{
    public async Task SaveAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Turn the database library's error into our own, so the core never needs to know the library.
            throw new StockChangedException();
        }
    }
}
