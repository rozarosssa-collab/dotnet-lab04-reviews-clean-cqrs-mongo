using Catalog.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Товар каталогу. Усі правила живуть у самій сутності: публічних setter-ів немає, ціна
/// перевіряється в конструкторі й у ChangePrice, залишок змінюється лише AddStock/RemoveStock.
/// </summary>
public class Product
{
    public const int NameMaxLength = 200;
    public const int SkuMaxLength = 32;

    public int Id { get; private set; }
    public string Sku { get; private set; } = "";
    public string Name { get; private set; } = "";
    public decimal Price { get; private set; }
    public RoastLevel RoastLevel { get; private set; }
    public int StockQuantity { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;     // 1:N

    public ProductDetail? Detail { get; private set; }          // 1:1

    public List<ProductTag> ProductTags { get; } = new();       // M:N через ProductTag

    private Product() { }                                       // для EF Core

    public Product(string name, string sku, decimal price, int categoryId,
        RoastLevel roastLevel = RoastLevel.None)
    {
        Name = ValidName(name);
        Sku = ValidSku(sku);
        Price = ValidPrice(price);
        CategoryId = ValidCategory(categoryId);
        RoastLevel = ValidRoast(roastLevel);
        CreatedAt = DateTime.UtcNow;
    }

    public void Rename(string name)
    {
        Name = ValidName(name);
        Touch();
    }

    public void ChangePrice(decimal newPrice)
    {
        Price = ValidPrice(newPrice);
        Touch();
    }

    public void ChangeRoastLevel(RoastLevel roastLevel)
    {
        RoastLevel = ValidRoast(roastLevel);
        Touch();
    }

    public void MoveToCategory(int categoryId)
    {
        CategoryId = ValidCategory(categoryId);
        Touch();
    }

    public void SetDetail(string? description, string? manufacturer)
    {
        if (Detail is null) Detail = new ProductDetail(description, manufacturer);
        else Detail.Update(description, manufacturer);
        Touch();
    }

    public void AddStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be positive");
        StockQuantity = checked(StockQuantity + quantity);
        Touch();
    }

    public void RemoveStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be positive");
        if (StockQuantity < quantity)
            throw new DomainException($"Only {StockQuantity} units available");
        StockQuantity -= quantity;
        Touch();
    }

    /// <summary>М'яке видалення: рядок лишається в БД, але зникає з вибірок (глобальний фільтр).</summary>
    public void MarkDeleted()
    {
        IsDeleted = true;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;

    private static string ValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name must not be empty");
        if (name.Length > NameMaxLength)
            throw new DomainException($"Product name must be at most {NameMaxLength} characters");
        return name.Trim();
    }

    private static string ValidSku(string sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU must not be empty");
        if (sku.Length > SkuMaxLength)
            throw new DomainException($"SKU must be at most {SkuMaxLength} characters");
        return sku.Trim();
    }

    private static decimal ValidPrice(decimal price)
    {
        if (price <= 0)
            throw new DomainException("Price must be positive");
        return decimal.Round(price, 2);
    }

    private static int ValidCategory(int categoryId)
    {
        if (categoryId <= 0)
            throw new DomainException("Category must be specified");
        return categoryId;
    }

    private static RoastLevel ValidRoast(RoastLevel level)
    {
        if (!Enum.IsDefined(level))
            throw new DomainException("Unknown roast level");
        return level;
    }
}
