using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Reviews.Domain.Entities;

namespace Reviews.Infrastructure.Persistence;

/// <summary>
/// Єдине місце, де створюються IMongoCollection. Репозиторії й запити беруть колекції звідси;
/// за межі Infrastructure вони не виходять.
/// </summary>
public class MongoDbContext(IMongoClient client, IOptions<MongoDbOptions> options)
{
    public const string ReviewsCollectionName = "reviews";
    public const string ProductStatsCollectionName = "productStats";

    private readonly IMongoDatabase _database = client.GetDatabase(options.Value.DatabaseName);

    public IMongoDatabase Database => _database;

    public IMongoCollection<Review> Reviews =>
        _database.GetCollection<Review>(ReviewsCollectionName);

    public IMongoCollection<ProductStats> ProductStats =>
        _database.GetCollection<ProductStats>(ProductStatsCollectionName);
}
