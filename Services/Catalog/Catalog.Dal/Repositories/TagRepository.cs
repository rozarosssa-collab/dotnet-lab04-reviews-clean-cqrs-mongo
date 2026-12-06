using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Dal.Repositories;

public class TagRepository : GenericRepository<Tag>, ITagRepository
{
    public TagRepository(CatalogDbContext context) : base(context) { }

    public Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default)
        => Set.AnyAsync(t => t.Name == name, ct);
}
