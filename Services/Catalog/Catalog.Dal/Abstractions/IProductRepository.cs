using Catalog.Domain.Entities;

namespace Catalog.Dal.Abstractions;

public interface IProductRepository : IGenericRepository<Product>
{
    /// <summary>Eager Loading: картка товару з усім пов'язаним одним запитом.</summary>
    Task<Product?> GetWithDetailsAsync(int id, CancellationToken ct = default);

    /// <summary>Перевіряє SKU серед усіх товарів, зокрема й м'яко видалених: унікальний індекс їх теж бачить.</summary>
    Task<bool> ExistsBySkuAsync(string sku, CancellationToken ct = default);
}
