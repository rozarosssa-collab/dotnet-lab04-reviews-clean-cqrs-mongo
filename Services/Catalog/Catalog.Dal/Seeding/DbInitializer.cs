using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Dal.Seeding;

/// <summary>
/// Програмний сідінг після MigrateAsync. Довідник категорій уже вставлено міграцією (HasData),
/// тут — товари, мітки й зв'язки. Перед кожною вставкою перевіряється наявність, тому
/// повторний запуск нічого не дублює.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(CatalogDbContext db, CancellationToken ct = default)
    {
        const int machines = 1, coffee = 2;      // Id із CategoryConfiguration.HasData

        if (!await db.Tags.AnyAsync(t => t.Name == "новинка", ct))
            db.Tags.Add(new Tag("новинка"));
        if (!await db.Tags.AnyAsync(t => t.Name == "знижка", ct))
            db.Tags.Add(new Tag("знижка"));
        await db.SaveChangesAsync(ct);

        if (await db.Products.IgnoreQueryFilters().AnyAsync(ct)) return;      // уже наповнено

        var products = new List<Product>
        {
            Make("Еспресо-машина", "ESP-001", 7499.00m, machines, RoastLevel.None, 12,
                "Напівавтоматична, 15 бар"),
            Make("Кавові зерна, 1 кг", "BEAN-100", 549.50m, coffee, RoastLevel.Medium, 150,
                "Арабіка, середнє обсмаження"),
            Make("Ріжкова кавомашина Pro", "ESP-002", 12990.00m, machines, RoastLevel.None, 5, null),
            Make("Кавомолка жорнова", "GRD-001", 2350.00m, machines, RoastLevel.None, 20, null),
            Make("Кавові зерна Ефіопія, 250 г", "BEAN-250-ETH", 289.00m, coffee, RoastLevel.Light, 80, null),
            Make("Кавові зерна Бразилія, 250 г", "BEAN-250-BRA", 249.00m, coffee, RoastLevel.Medium, 95, null),
            Make("Кавові зерна Колумбія, 1 кг", "BEAN-1000-COL", 620.00m, coffee, RoastLevel.Dark, 60, null),
            Make("Мелена кава для фільтра, 500 г", "GRND-500", 330.00m, coffee, RoastLevel.Medium, 70, null),
            Make("Кава без кофеїну, 250 г", "DECAF-250", 310.00m, coffee, RoastLevel.Light, 25, null),
            Make("Френч-прес 600 мл", "FP-600", 790.00m, machines, RoastLevel.None, 30, null),
            Make("Паперові фільтри V60 (100 шт.)", "FLT-V60", 189.00m, machines, RoastLevel.None, 200, null),
            Make("Гейзерна кавоварка 300 мл", "MOKA-300", 960.00m, machines, RoastLevel.None, 18, null),
        };
        db.Products.AddRange(products);
        await db.SaveChangesAsync(ct);

        var news = await db.Tags.SingleAsync(t => t.Name == "новинка", ct);
        var sale = await db.Tags.SingleAsync(t => t.Name == "знижка", ct);
        db.ProductTags.AddRange(
            new ProductTag(products[0].Id, news.Id),
            new ProductTag(products[4].Id, news.Id),
            new ProductTag(products[2].Id, sale.Id));
        await db.SaveChangesAsync(ct);
    }

    private static Product Make(string name, string sku, decimal price, int categoryId,
        RoastLevel roast, int stock, string? description)
    {
        var product = new Product(name, sku, price, categoryId, roast);
        product.AddStock(stock);
        if (description is not null) product.SetDetail(description, null);
        return product;
    }
}
