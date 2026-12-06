using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Dal.Repositories;

public class ProductRepository : GenericRepository<Product>, IProductRepository
{
    public ProductRepository(CatalogDbContext context) : base(context) { }

    // Eager Loading: один запит із JOIN-ами замість окремого звернення на кожну навігацію
    public Task<Product?> GetWithDetailsAsync(int id, CancellationToken ct = default)
        => Set.Include(p => p.Category)
              .Include(p => p.Detail)
              .Include(p => p.ProductTags).ThenInclude(pt => pt.Tag)
              .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsBySkuAsync(string sku, CancellationToken ct = default)
        => Set.IgnoreQueryFilters().AnyAsync(p => p.Sku == sku, ct);
}
