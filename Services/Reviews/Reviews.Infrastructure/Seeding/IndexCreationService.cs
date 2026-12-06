using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Reviews.Domain.Entities;
using Reviews.Infrastructure.Persistence;

namespace Reviews.Infrastructure.Seeding;

/// <summary>
/// Створює індекси під час старту. Імена й ключі збігаються зі скриптом db/p3/collections.js,
/// тому повторне створення (хоч скриптом, хоч застосунком) безпечне: MongoDB не дублює наявний індекс.
/// </summary>
public sealed class IndexCreationService(MongoDbContext context, ILogger<IndexCreationService> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        var keys = Builders<Review>.IndexKeys;

        await context.Reviews.Indexes.CreateManyAsync(
        [
            // складений: «опубліковані відгуки товару, найновіші першими» — і фільтр, і сортування
            new CreateIndexModel<Review>(
                keys.Ascending(r => r.ProductId).Ascending(r => r.IsPublished).Descending(r => r.CreatedAt),
                new CreateIndexOptions { Name = "ix_product_published_created" }),

            // унікальний: один відгук від покупця на товар
            new CreateIndexModel<Review>(
                keys.Ascending(r => r.ProductId).Ascending(r => r.Author.CustomerId),
                new CreateIndexOptions { Name = "ux_product_customer", Unique = true }),

            // текстовий: повнотекстовий пошук по тексту відгуку
            new CreateIndexModel<Review>(
                keys.Text(r => r.Text),
                new CreateIndexOptions { Name = "tx_review_text" })
        ], ct);

        await context.ProductStats.Indexes.CreateOneAsync(
            new CreateIndexModel<ProductStats>(
                Builders<ProductStats>.IndexKeys.Ascending(s => s.ProductId),
                new CreateIndexOptions { Name = "ux_product_stats", Unique = true }),
            cancellationToken: ct);

        logger.LogInformation("MongoDB indexes are ready");
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
