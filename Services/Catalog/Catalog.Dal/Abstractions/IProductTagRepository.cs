using Catalog.Domain.Entities;

namespace Catalog.Dal.Abstractions;

public interface IProductTagRepository : IGenericRepository<ProductTag>
{
    Task<ProductTag?> FindAsync(int productId, int tagId, CancellationToken ct = default);

    /// <summary>
    /// LINQ to Entities: товари з міткою, додані не раніше вказаної дати. Вибірка йде через
    /// проміжну сутність, бо дата AddedAt живе саме в ній.
    /// </summary>
    Task<IReadOnlyList<Product>> GetRecentlyTaggedAsync(string tagName, DateTime since,
        CancellationToken ct = default);
}
