using Catalog.Dal.Abstractions;
using Catalog.Dal.Repositories;
using Catalog.Domain.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Dal;

public class UnitOfWork : IUnitOfWork
{
    private readonly CatalogDbContext _context;

    public UnitOfWork(CatalogDbContext context)
    {
        _context = context;
        Products = new ProductRepository(context);
        Categories = new CategoryRepository(context);
        Tags = new TagRepository(context);
        ProductTags = new ProductTagRepository(context);
    }

    public IProductRepository Products { get; }
    public ICategoryRepository Categories { get; }
    public ITagRepository Tags { get; }
    public IProductTagRepository ProductTags { get; }

    /// <summary>
    /// Єдина точка збереження. SaveChanges виконується в одній транзакції; помилки БД, що
    /// означають конфлікт даних, перетворюються на ConflictException, а не йдуть у API як 500.
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ConflictException("Record with the same unique value already exists");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            throw new ConflictException("The record is referenced by other records or points to a missing one");
        }
    }
}
