using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Dal.Repositories;

public class ProductTagRepository : GenericRepository<ProductTag>, IProductTagRepository
{
    public ProductTagRepository(CatalogDbContext context) : base(context) { }

    // Ключ проміжної сутності складений, тому пошук за одним int-ключем тут не має сенсу
    public override Task<ProductTag?> GetByIdAsync(int id, CancellationToken ct = default)
        => throw new NotSupportedException("ProductTag has a composite key; use FindAsync(productId, tagId)");

    public Task<ProductTag?> FindAsync(int productId, int tagId, CancellationToken ct = default)
        => Set.FirstOrDefaultAsync(pt => pt.ProductId == productId && pt.TagId == tagId, ct);

    // M:N через проміжну сутність: фільтр і сортування — за її власним полем AddedAt
    public async Task<IReadOnlyList<Product>> GetRecentlyTaggedAsync(string tagName, DateTime since,
        CancellationToken ct = default)
        => await Set
            .Where(pt => pt.Tag.Name == tagName && pt.AddedAt >= since)
            .OrderByDescending(pt => pt.AddedAt)
            .Select(pt => pt.Product)
            .AsNoTracking()
            .ToListAsync(ct);
}
