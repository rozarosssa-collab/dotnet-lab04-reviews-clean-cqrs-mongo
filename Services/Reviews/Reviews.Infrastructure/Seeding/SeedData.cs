using Reviews.Domain.Entities;
using Reviews.Domain.ValueObjects;

namespace Reviews.Infrastructure.Seeding;

/// <summary>Початкові відгуки (ті самі покупці й товари, що в db/p3/seed.js і в сідах каталогу).</summary>
internal static class SeedData
{
    private static readonly Guid Vlad = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Anna = new("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Olena = new("55555555-5555-5555-5555-555555555555");
    private static readonly Guid Commenter = new("33333333-3333-3333-3333-333333333333");

    public static List<Review> CreateReviews()
    {
        var espressoMachine = new Review(1, "Еспресо-машина", new Author(Vlad, "Влад"), new Rating(5),
            "Працює тихо, кава густа. Збирається без інструкції.", isVerifiedPurchase: true);
        espressoMachine.AddComment(Commenter, "А на скільки чашок вистачає резервуара?");
        espressoMachine.Publish();

        var espressoMachine2 = new Review(1, "Еспресо-машина", new Author(Olena, "Олена"), new Rating(4),
            "Гарна машина, але капучинатор потребує чищення після кожного користування.");
        espressoMachine2.Publish();

        var beans = new Review(2, "Кавові зерна, 1 кг", new Author(Anna, "Анна"), new Rating(4),
            "Нормальні зерна за свою ціну.");        // не опублікований: чекає модерації

        var ethiopia = new Review(5, "Кавові зерна Ефіопія, 250 г", new Author(Vlad, "Влад"), new Rating(5),
            "Яскравий фруктовий смак, найкраще для V60.", isVerifiedPurchase: true);
        ethiopia.Publish();

        return [espressoMachine, espressoMachine2, beans, ethiopia];
    }

    /// <summary>Статистика за опублікованими відгуками з <see cref="CreateReviews"/>.</summary>
    public static List<ProductStats> CreateStats(IEnumerable<Review> reviews) =>
        reviews
            .Where(r => r.IsPublished)
            .GroupBy(r => (r.ProductId, r.ProductName))
            .Select(g =>
            {
                var stats = new ProductStats(g.Key.ProductId, g.Key.ProductName);
                stats.Recalculate(g.Count(), g.Average(r => r.Rating.Value));
                return stats;
            })
            .ToList();
}
