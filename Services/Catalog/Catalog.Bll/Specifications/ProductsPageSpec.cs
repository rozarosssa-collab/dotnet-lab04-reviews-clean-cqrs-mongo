using Ardalis.Specification;
using Catalog.Bll.Dto;
using Catalog.Domain.Entities;

namespace Catalog.Bll.Specifications;

/// <summary>
/// Та сама фільтрація плюс Include категорії, сортування за дозволеним полем і Skip/Take.
/// Ключ Id у кінці сортування робить порядок стабільним між сторінками.
/// </summary>
public class ProductsPageSpec : ProductsFilterSpec
{
    public static readonly IReadOnlyList<string> SortFields = new[] { "name", "price", "created" };

    public ProductsPageSpec(ProductQuery q, int pageSize) : base(q)
    {
        Query.Include(p => p.Category);

        var desc = string.Equals(q.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        switch (q.SortBy.ToLowerInvariant())
        {
            case "price":
                if (desc) Query.OrderByDescending(p => p.Price).ThenBy(p => p.Id);
                else Query.OrderBy(p => p.Price).ThenBy(p => p.Id);
                break;
            case "created":
                if (desc) Query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id);
                else Query.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id);
                break;
            default:
                if (desc) Query.OrderByDescending(p => p.Name).ThenBy(p => p.Id);
                else Query.OrderBy(p => p.Name).ThenBy(p => p.Id);
                break;
        }

        Query.Skip((q.Page - 1) * pageSize).Take(pageSize);
    }
}
