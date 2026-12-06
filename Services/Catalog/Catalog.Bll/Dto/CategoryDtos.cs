using System.ComponentModel.DataAnnotations;

namespace Catalog.Bll.Dto;

public class CreateCategoryDto
{
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
}

public record CategoryDto(int Id, string Name);

public record CategoryProductDto(int Id, string Name, string Sku, decimal Price, int StockQuantity);

public record CategoryWithProductsDto(int Id, string Name, IReadOnlyList<CategoryProductDto> Products);
