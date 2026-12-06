using Reviews.Domain.Entities;

namespace Reviews.Domain.Interfaces;

public interface IProductStatsRepository
{
    Task<ProductStats?> GetByProductAsync(int productId, CancellationToken ct = default);

    /// <summary>Додає статистику або замінює наявну (рядок продукту в колекції один).</summary>
    Task SaveAsync(ProductStats stats, CancellationToken ct = default);
}
