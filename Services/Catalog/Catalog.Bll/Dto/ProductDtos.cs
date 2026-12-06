using System.ComponentModel.DataAnnotations;

namespace Catalog.Bll.Dto;

// ---------- вхідні контракти ----------
// Прості правила (обов'язковість, довжина) — атрибути DataAnnotations; формат SKU, ціна,
// ступінь обсмаження та інші правила — у FluentValidation (папка Validation). Одне правило
// живе лише в одному місці.

public class CreateProductDto
{
    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    [Required, StringLength(32)]
    public string Sku { get; set; } = "";

    public decimal Price { get; set; }

    public int CategoryId { get; set; }

    /// <summary>light, medium або dark; порожнє значення — без позначки.</summary>
    public string? RoastLevel { get; set; }

    public string? Description { get; set; }

    [StringLength(100)]
    public string? Manufacturer { get; set; }
}

public class UpdateProductDto
{
    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    public int CategoryId { get; set; }

    public string? RoastLevel { get; set; }

    public string? Description { get; set; }

    [StringLength(100)]
    public string? Manufacturer { get; set; }
}

public class ChangePriceDto
{
    public decimal Price { get; set; }
}

public class StockChangeDto
{
    public int Quantity { get; set; }
}

// ---------- вихідні контракти ----------

public record ProductDto(int Id, string Name, string Sku, decimal Price, int StockQuantity,
    string RoastLevel, int CategoryId, string CategoryName);

public record ProductTagDto(int TagId, string Name, DateTime AddedAt);

public record ProductDetailsDto(int Id, string Name, string Sku, decimal Price, int StockQuantity,
    string RoastLevel, int CategoryId, string CategoryName, string? Description, string? Manufacturer,
    DateTime CreatedAt, DateTime? UpdatedAt, IReadOnlyList<ProductTagDto> Tags);
