using Ardalis.Specification;
using Catalog.Bll.Dto;
using Catalog.Domain.Entities;

namespace Catalog.Bll.Specifications;

/// <summary>
/// Критерії вибірки товарів: пошук за назвою, діапазон цін, категорія. Без сортування й
/// сторінки — саме цю специфікацію використовує підрахунок totalCount.
/// </summary>
public class ProductsFilterSpec : Specification<Product>
{
    public ProductsFilterSpec(ProductQuery q)
    {
        Query.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
            Query.Where(p => p.Name.Contains(q.Search));
        if (q.MinPrice is not null)
            Query.Where(p => p.Price >= q.MinPrice);
        if (q.MaxPrice is not null)
            Query.Where(p => p.Price <= q.MaxPrice);
        if (q.CategoryId is not null)
            Query.Where(p => p.CategoryId == q.CategoryId);
    }
}
