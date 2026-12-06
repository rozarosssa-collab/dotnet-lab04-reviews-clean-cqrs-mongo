using Ardalis.Specification;
using Catalog.Domain.Entities;

namespace Catalog.Bll.Specifications;

/// <summary>Товари, яких лишилося не більше за поріг, — найменший залишок першим.</summary>
public class LowStockProductsSpec : Specification<Product>
{
    public LowStockProductsSpec(int threshold)
    {
        Query.AsNoTracking()
            .Where(p => p.StockQuantity <= threshold)
            .Include(p => p.Category)
            .OrderBy(p => p.StockQuantity).ThenBy(p => p.Name);
    }
}
