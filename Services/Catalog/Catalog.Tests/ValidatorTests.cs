using Catalog.Bll.Dto;
using Catalog.Bll.Validation;

namespace Catalog.Tests;

public class ValidatorTests
{
    private static CreateProductDto Valid() => new()
    {
        Name = "Кава", Sku = "COF-1", Price = 10, CategoryId = 1, RoastLevel = "medium"
    };

    [Fact]
    public void CreateProduct_ValidInput_Passes()
        => Assert.True(new CreateProductDtoValidator().Validate(Valid()).IsValid);

    [Theory]
    [InlineData("lower-case")]
    [InlineData("WITH SPACE")]
    [InlineData("КИРИЛИЦЯ")]
    public void CreateProduct_BadSku_FailsOnSku(string sku)
    {
        var dto = Valid();
        dto.Sku = sku;

        var result = new CreateProductDtoValidator().Validate(dto);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductDto.Sku));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateProduct_NonPositivePrice_Fails(decimal price)
    {
        var dto = Valid();
        dto.Price = price;

        Assert.False(new CreateProductDtoValidator().Validate(dto).IsValid);
    }

    [Fact]
    public void CreateProduct_UnknownRoast_Fails()
    {
        var dto = Valid();
        dto.RoastLevel = "burnt";

        Assert.False(new CreateProductDtoValidator().Validate(dto).IsValid);
    }

    [Fact]
    public void Query_ReportsEachBrokenField()
    {
        var result = new ProductQueryValidator().Validate(new ProductQuery(Page: 0, SortBy: "secret", SortDir: "sideways"));

        Assert.Equal(new[] { "Page", "SortBy", "SortDir" }, result.Errors.Select(e => e.PropertyName).OrderBy(n => n));
    }

    [Fact]
    public void Query_MaxPriceBelowMinPrice_Fails()
    {
        var result = new ProductQueryValidator().Validate(new ProductQuery(MinPrice: 10, MaxPrice: 5));

        Assert.False(result.IsValid);
    }
}
