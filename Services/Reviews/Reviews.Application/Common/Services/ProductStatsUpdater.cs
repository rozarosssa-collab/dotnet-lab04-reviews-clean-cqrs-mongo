using Reviews.Application.Common.Interfaces;
using Reviews.Domain.Entities;
using Reviews.Domain.Interfaces;

namespace Reviews.Application.Common.Services;

/// <summary>
/// Перераховує денормалізовану статистику товару за опублікованими відгуками.
/// Рахує сама база (aggregation), тому повторний виклик завжди дає правильний результат.
/// </summary>
public sealed class ProductStatsUpdater(IReviewQueries queries, IProductStatsRepository stats)
{
    public async Task RefreshAsync(int productId, string productName, CancellationToken ct)
    {
        var summary = await queries.GetRatingSummaryAsync(productId, ct);
        var entity = await stats.GetByProductAsync(productId, ct) ?? new ProductStats(productId, productName);

        entity.Recalculate(summary.Count, summary.Average);
        await stats.SaveAsync(entity, ct);
    }
}
