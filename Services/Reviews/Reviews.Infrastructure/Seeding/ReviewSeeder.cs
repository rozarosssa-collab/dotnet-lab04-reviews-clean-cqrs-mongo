using MongoDB.Driver;
using Reviews.Application.Common.Interfaces;
using Reviews.Infrastructure.Persistence;

namespace Reviews.Infrastructure.Seeding;

public sealed class ReviewSeeder(MongoDbContext context) : IDataSeeder
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await context.Reviews.EstimatedDocumentCountAsync(cancellationToken: ct) > 0)
            return;                                     // колекція вже наповнена

        await context.Reviews.InsertManyAsync(SeedData.CreateReviews(), cancellationToken: ct);
    }
}
