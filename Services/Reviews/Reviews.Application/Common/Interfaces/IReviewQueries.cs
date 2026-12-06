using Reviews.Application.Common.Models;
using Reviews.Application.Dto;

namespace Reviews.Application.Common.Interfaces;

/// <summary>
/// Сторона читання: реалізація в Infrastructure бере з MongoDB лише потрібні поля
/// (проєкція одразу в DTO), а пагінацію й фільтри виконує сама база.
/// Application не знає про IMongoCollection.
/// </summary>
public interface IReviewQueries
{
    Task<ReviewDetailsDto?> GetByIdAsync(string id, CancellationToken ct = default);

    Task<PagedResult<ReviewDto>> GetListAsync(
        int? productId, string? search, bool? isPublished, int page, int pageSize,
        CancellationToken ct = default);

    /// <summary>Кількість і середня оцінка опублікованих відгуків товару (aggregation pipeline).</summary>
    Task<RatingSummary> GetRatingSummaryAsync(int productId, CancellationToken ct = default);

    Task<ProductStatsDto?> GetProductStatsAsync(int productId, CancellationToken ct = default);
}

public sealed record RatingSummary(int Count, double Average);
