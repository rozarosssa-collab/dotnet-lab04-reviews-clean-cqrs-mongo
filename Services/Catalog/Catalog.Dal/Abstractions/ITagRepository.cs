using Catalog.Domain.Entities;

namespace Catalog.Dal.Abstractions;

public interface ITagRepository : IGenericRepository<Tag>
{
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
}
