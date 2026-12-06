using Catalog.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>Зв'язок 1:1 з товаром: ProductId одночасно первинний і зовнішній ключ.</summary>
public class ProductDetail
{
    public const int ManufacturerMaxLength = 100;

    public int ProductId { get; private set; }
    public Product Product { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Manufacturer { get; private set; }

    private ProductDetail() { }

    public ProductDetail(string? description, string? manufacturer) => Update(description, manufacturer);

    public void Update(string? description, string? manufacturer)
    {
        if (manufacturer is { Length: > ManufacturerMaxLength })
            throw new DomainException($"Manufacturer must be at most {ManufacturerMaxLength} characters");

        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Manufacturer = string.IsNullOrWhiteSpace(manufacturer) ? null : manufacturer.Trim();
    }
}
