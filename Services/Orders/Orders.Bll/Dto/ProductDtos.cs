using System.ComponentModel.DataAnnotations;

namespace Orders.Bll.Dto;

public class CreateProductDto
{
    /// <summary>Ідентифікатор товару в каталозі.</summary>
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = "";

    [Range(typeof(decimal), "0", "1000000")]
    public decimal Price { get; set; }
}

public class UpdateProductDto
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = "";

    [Range(typeof(decimal), "0", "1000000")]
    public decimal Price { get; set; }
}

public record ProductDto(int Id, string Name, decimal Price, DateTime UpdatedAt);
