using Orders.Domain.Models;

namespace Orders.Dal.Abstractions;

public interface IProductRepository : IGenericRepository<Product>
{
    Task<bool> UpdateAsync(Product product, CancellationToken ct = default);
}
