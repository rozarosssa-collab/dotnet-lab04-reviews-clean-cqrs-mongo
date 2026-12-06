using MongoDB.Driver;
using Reviews.Application.Common.Interfaces;
using Reviews.Infrastructure.Persistence;

namespace Reviews.Infrastructure.Seeding;

public sealed class ProductStatsSeeder(MongoDbContext context) : IDataSeeder
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await context.ProductStats.EstimatedDocumentCountAsync(cancellationToken: ct) > 0)
            return;

        await context.ProductStats.InsertManyAsync(
            SeedData.CreateStats(SeedData.CreateReviews()), cancellationToken: ct);
    }
}
