using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Models;
using Reviews.Application.Dto;
using Reviews.Domain.Entities;

namespace Reviews.Infrastructure.Persistence;

/// <summary>
/// Сторона читання. Фільтри, сортування, skip/limit і підрахунок виконує MongoDB, а з документа
/// вибираються лише потрібні поля: проєкція одразу плоска, без підняття сутності Review.
/// </summary>
public sealed class ReviewQueries(MongoDbContext context) : IReviewQueries
{
    // плоска проєкція: поля вкладених author і rating піднімаються на верхній рівень,
    // кількість коментарів рахує сама база, самі коментарі в список не потрапляють
    private static readonly BsonDocument ListProjection = new()
    {
        { "productId", 1 },
        { "productName", 1 },
        { "customerId", "$author.customerId" },
        { "authorName", "$author.displayName" },
        { "rating", "$rating.value" },
        { "text", 1 },
        { "isPublished", 1 },
        { "isVerifiedPurchase", 1 },
        { "commentsCount", new BsonDocument("$size",
            new BsonDocument("$ifNull", new BsonArray { "$comments", new BsonArray() })) },
        { "version", 1 },
        { "createdAt", 1 },
        { "updatedAt", 1 }
    };

    private static readonly BsonDocument DetailsProjection = new()
    {
        { "productId", 1 },
        { "productName", 1 },
        { "customerId", "$author.customerId" },
        { "authorName", "$author.displayName" },
        { "rating", "$rating.value" },
        { "text", 1 },
        { "isPublished", 1 },
        { "isVerifiedPurchase", 1 },
        { "version", 1 },
        { "createdAt", 1 },
        { "updatedAt", 1 },
        { "comments", 1 }
    };

    public async Task<ReviewDetailsDto?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var objectId = ObjectId.Parse(id);

        var row = await context.Reviews
            .Find(r => r.Id == objectId)
            .Project<ReviewRow>(DetailsProjection)
            .FirstOrDefaultAsync(ct);

        return row is null
            ? null
            : new ReviewDetailsDto(
                row.Id.ToString(), row.ProductId, row.ProductName, row.CustomerId, row.AuthorName,
                row.Rating, row.Text, row.IsPublished, row.IsVerifiedPurchase, row.Version,
                row.CreatedAt, row.UpdatedAt,
                row.Comments.Select(c => new CommentDto(c.CustomerId, c.Text, c.CreatedAt)).ToList());
    }

    public async Task<PagedResult<ReviewDto>> GetListAsync(
        int? productId, string? search, bool? isPublished, int page, int pageSize, CancellationToken ct = default)
    {
        var filters = Builders<Review>.Filter;
        var filter = filters.Empty;

        if (productId is { } pid)
            filter &= filters.Eq(r => r.ProductId, pid);
        if (isPublished is { } published)
            filter &= filters.Eq(r => r.IsPublished, published);
        if (!string.IsNullOrWhiteSpace(search))
            filter &= filters.Text(search);              // потребує text-індексу

        var total = await context.Reviews.CountDocumentsAsync(filter, cancellationToken: ct);

        var rows = await context.Reviews
            .Find(filter)
            .Sort(Builders<Review>.Sort.Descending(r => r.CreatedAt).Descending(r => r.Id))
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .Project<ReviewRow>(ListProjection)
            .ToListAsync(ct);

        var items = rows
            .Select(row => new ReviewDto(
                row.Id.ToString(), row.ProductId, row.ProductName, row.CustomerId, row.AuthorName,
                row.Rating, row.Text, row.IsPublished, row.IsVerifiedPurchase, row.CommentsCount,
                row.Version, row.CreatedAt, row.UpdatedAt))
            .ToList();

        return new PagedResult<ReviewDto>(items, total, page, pageSize);
    }

    public async Task<RatingSummary> GetRatingSummaryAsync(int productId, CancellationToken ct = default)
    {
        var group = await context.Reviews.Aggregate()
            .Match(r => r.ProductId == productId && r.IsPublished)
            .Group(r => r.ProductId, g => new { Count = g.Count(), Average = g.Average(r => r.Rating.Value) })
            .FirstOrDefaultAsync(ct);

        return group is null ? new RatingSummary(0, 0) : new RatingSummary(group.Count, group.Average);
    }

    public async Task<ProductStatsDto?> GetProductStatsAsync(int productId, CancellationToken ct = default) =>
        await context.ProductStats
            .Find(s => s.ProductId == productId)
            .Project(s => new ProductStatsDto(s.ProductId, s.ProductName, s.AverageRating, s.ReviewCount))
            .FirstOrDefaultAsync(ct);

    // Плоскі класи для десеріалізації проєкцій; поза цим файлом вони нікому не потрібні.
    private sealed class ReviewRow
    {
        public ObjectId Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public Guid CustomerId { get; set; }
        public string AuthorName { get; set; } = "";
        public int Rating { get; set; }
        public string Text { get; set; } = "";
        public bool IsPublished { get; set; }
        public bool IsVerifiedPurchase { get; set; }
        public int CommentsCount { get; set; }
        public int Version { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<CommentRow> Comments { get; set; } = new();
    }

    private sealed class CommentRow
    {
        public Guid CustomerId { get; set; }
        public string Text { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
