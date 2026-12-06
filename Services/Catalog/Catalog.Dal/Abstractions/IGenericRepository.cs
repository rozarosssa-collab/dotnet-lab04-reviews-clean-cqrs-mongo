using Ardalis.Specification;

namespace Catalog.Dal.Abstractions;

/// <summary>
/// Той самий контракт, що й у Лаб. 02, але тепер його реалізує EF Core через DbSet&lt;T&gt;.
/// Репозиторій лише змінює стан сутностей у контексті; зберігає зміни Unit of Work.
/// </summary>
public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Delete(T entity);

    // Specification pattern: репозиторій лише застосовує специфікацію через WithSpecification
    Task<IReadOnlyList<T>> ListAsync(ISpecification<T> specification, CancellationToken ct = default);
    Task<int> CountAsync(ISpecification<T> specification, CancellationToken ct = default);
}
