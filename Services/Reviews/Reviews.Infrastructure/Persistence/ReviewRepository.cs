using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.Interfaces;

namespace Reviews.Infrastructure.Persistence;

public sealed class ReviewRepository(MongoDbContext context) : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews = context.Reviews;

    public async Task<Review?> GetByIdAsync(ObjectId id, CancellationToken ct = default) =>
        await _reviews.Find(r => r.Id == id).FirstOrDefaultAsync(ct);

    public Task<bool> ExistsAsync(int productId, Guid customerId, CancellationToken ct = default) =>
        _reviews.Find(r => r.ProductId == productId && r.Author.CustomerId == customerId).AnyAsync(ct);

    public Task AddAsync(Review review, CancellationToken ct = default) =>
        _reviews.InsertOneAsync(review, cancellationToken: ct);

    /// <summary>
    /// Оптимістична конкурентність: документ замінюється лише якщо його версія в базі збігається з тією,
    /// що була в сутності на момент читання. Інакше хтось змінив відгук раніше.
    /// </summary>
    public async Task UpdateAsync(Review review, CancellationToken ct = default)
    {
        var expectedVersion = review.Version;
        review.BumpVersion();

        var result = await _reviews.ReplaceOneAsync(
            r => r.Id == review.Id && r.Version == expectedVersion,
            review,
            cancellationToken: ct);

        if (result.MatchedCount == 0)
            throw new ConflictException(
                $"Review {review.Id} was modified or deleted by someone else (expected version {expectedVersion})");
    }

    public async Task<bool> DeleteAsync(ObjectId id, CancellationToken ct = default)
    {
        var result = await _reviews.DeleteOneAsync(r => r.Id == id, ct);
        return result.DeletedCount > 0;
    }
}
