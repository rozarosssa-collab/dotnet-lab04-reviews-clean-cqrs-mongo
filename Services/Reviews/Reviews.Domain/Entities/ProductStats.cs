using Reviews.Domain.Common;
using Reviews.Domain.Exceptions;
using Reviews.Domain.ValueObjects;

namespace Reviews.Domain.Entities;

/// <summary>
/// Денормалізована статистика товару (колекція productStats): швидко показати середню оцінку,
/// не рахуючи її щоразу по всіх відгуках. Перераховується після публікації, зміни й видалення відгуків,
/// тому між відгуками й статистикою можлива короткочасна розбіжність (eventual consistency).
/// </summary>
public sealed class ProductStats : BaseEntity
{
    private ProductStats() { }

    public ProductStats(int productId, string productName)
    {
        if (productId <= 0)
            throw new DomainException("ProductId must be positive");
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("ProductName is required");

        ProductId = productId;
        ProductName = productName.Trim();
    }

    public int ProductId { get; private set; }
    public string ProductName { get; private set; } = "";
    public double AverageRating { get; private set; }
    public int ReviewCount { get; private set; }

    public void Recalculate(int reviewCount, double averageRating)
    {
        if (reviewCount < 0)
            throw new DomainException("ReviewCount must not be negative");
        if (reviewCount > 0 && (averageRating < Rating.Min || averageRating > Rating.Max))
            throw new DomainException("AverageRating is out of range");

        ReviewCount = reviewCount;
        AverageRating = reviewCount == 0 ? 0 : Math.Round(averageRating, 2);
        Touch();
    }
}
