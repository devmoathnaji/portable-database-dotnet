using Microsoft.EntityFrameworkCore;
using Shop.Core;

namespace Shop.Data.Vendor;

/// <summary>PostgreSQL compares text exactly: "laptop" does not match "Laptop". ILIKE is its way to ignore case.</summary>
public class PostgresProductSearch(ShopDbContext db) : IProductSearch
{
    public async Task<IReadOnlyList<Product>> SearchAsync(string text, CancellationToken ct = default)
    {
        var pattern = LikePattern.Contains(text);
        return await db.Products
            .Where(p => EF.Functions.ILike(p.Name, pattern, LikePattern.Escape))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }
}
