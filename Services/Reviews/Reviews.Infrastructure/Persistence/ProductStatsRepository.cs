using MongoDB.Driver;
using Reviews.Domain.Entities;
using Reviews.Domain.Interfaces;

namespace Reviews.Infrastructure.Persistence;

public sealed class ProductStatsRepository(MongoDbContext context) : IProductStatsRepository
{
    private readonly IMongoCollection<ProductStats> _stats = context.ProductStats;

    public async Task<ProductStats?> GetByProductAsync(int productId, CancellationToken ct = default) =>
        await _stats.Find(s => s.ProductId == productId).FirstOrDefaultAsync(ct);

    public async Task SaveAsync(ProductStats stats, CancellationToken ct = default)
    {
        stats.BumpVersion();
        await _stats.ReplaceOneAsync(
            s => s.Id == stats.Id, stats, new ReplaceOptions { IsUpsert = true }, ct);
    }
}
