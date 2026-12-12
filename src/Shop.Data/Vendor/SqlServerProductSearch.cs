using Microsoft.EntityFrameworkCore;
using Shop.Core;

namespace Shop.Data.Vendor;

/// <summary>SQL Server has no ILIKE. We name a collation that ignores case, so the result does not depend on how the server was installed.</summary>
public class SqlServerProductSearch(ShopDbContext db) : IProductSearch
{
    private const string IgnoreCase = "Latin1_General_100_CI_AS";

    public async Task<IReadOnlyList<Product>> SearchAsync(string text, CancellationToken ct = default)
    {
        var pattern = LikePattern.Contains(text);
        return await db.Products
            .Where(p => EF.Functions.Like(EF.Functions.Collate(p.Name, IgnoreCase), pattern, LikePattern.Escape))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }
}
