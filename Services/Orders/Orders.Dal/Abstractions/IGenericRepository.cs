namespace Orders.Dal.Abstractions;

/// <summary>Спільний CRUD для сутностей із цілочисельним ключем.</summary>
public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Додає запис і повертає його ключ.</summary>
    Task<int> AddAsync(T entity, CancellationToken ct = default);

    /// <summary>Повертає false, якщо запису з таким ключем немає.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
