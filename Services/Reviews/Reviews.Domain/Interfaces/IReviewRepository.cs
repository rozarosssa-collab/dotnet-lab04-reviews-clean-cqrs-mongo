using MongoDB.Bson;
using Reviews.Domain.Entities;

namespace Reviews.Domain.Interfaces;

/// <summary>Інтерфейс у домені, реалізація — в Infrastructure.</summary>
public interface IReviewRepository
{
    Task<Review?> GetByIdAsync(ObjectId id, CancellationToken ct = default);

    /// <summary>Чи залишав цей покупець відгук на цей товар.</summary>
    Task<bool> ExistsAsync(int productId, Guid customerId, CancellationToken ct = default);

    Task AddAsync(Review review, CancellationToken ct = default);

    /// <summary>
    /// Оновлює документ лише якщо в базі досі лежить версія, яку ми прочитали;
    /// інакше кидає <see cref="Exceptions.ConflictException"/>.
    /// </summary>
    Task UpdateAsync(Review review, CancellationToken ct = default);

    /// <returns>false, якщо документа з таким Id немає.</returns>
    Task<bool> DeleteAsync(ObjectId id, CancellationToken ct = default);
}
