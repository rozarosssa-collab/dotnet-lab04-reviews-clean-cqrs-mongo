using Catalog.Domain.Entities;

namespace Catalog.Dal.Abstractions;

public interface ICategoryRepository : IGenericRepository<Category>
{
    /// <summary>Explicit Loading: категорія і, окремим запитом, її товари.</summary>
    Task<Category?> GetWithProductsAsync(int id, CancellationToken ct = default);

    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
}
