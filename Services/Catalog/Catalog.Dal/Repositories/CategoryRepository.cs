using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Dal.Repositories;

public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
{
    public CategoryRepository(CatalogDbContext context) : base(context) { }

    // Explicit Loading: категорія вантажиться окремо, товари — другим запитом і лише тут, де вони потрібні
    public async Task<Category?> GetWithProductsAsync(int id, CancellationToken ct = default)
    {
        var category = await Set.FirstOrDefaultAsync(c => c.Id == id, ct);          // 1-й запит
        if (category is null) return null;

        await Context.Entry(category).Collection(c => c.Products)
            .Query()
            .OrderBy(p => p.Name)
            .LoadAsync(ct);                                                         // 2-й запит

        return category;
    }

    public Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default)
        => Set.AnyAsync(c => c.Name == name, ct);
}
