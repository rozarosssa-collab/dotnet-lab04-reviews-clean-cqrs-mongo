using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;

namespace Catalog.Tests;

public class ProductEntityTests
{
    private static Product NewProduct(decimal price = 100) => new("Кава", "COF-1", price, categoryId: 2);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_NonPositivePrice_Throws(decimal price)
    {
        Assert.Throws<DomainException>(() => NewProduct(price));
    }

    [Fact]
    public void Constructor_EmptyName_Throws()
    {
        Assert.Throws<DomainException>(() => new Product(" ", "COF-1", 10, 1));
    }

    [Fact]
    public void RemoveStock_MoreThanAvailable_ThrowsAndKeepsStock()
    {
        var product = NewProduct();
        product.AddStock(3);

        var ex = Assert.Throws<DomainException>(() => product.RemoveStock(5));

        Assert.Equal("Only 3 units available", ex.Message);
        Assert.Equal(3, product.StockQuantity);
    }

    [Fact]
    public void AddAndRemoveStock_ChangeQuantityAndTouchUpdatedAt()
    {
        var product = NewProduct();
        Assert.Null(product.UpdatedAt);

        product.AddStock(10);
        product.RemoveStock(4);

        Assert.Equal(6, product.StockQuantity);
        Assert.NotNull(product.UpdatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StockChange_NonPositiveQuantity_Throws(int quantity)
    {
        var product = NewProduct();
        Assert.Throws<DomainException>(() => product.AddStock(quantity));
        Assert.Throws<DomainException>(() => product.RemoveStock(quantity));
    }

    [Fact]
    public void ChangePrice_RoundsToTwoDecimals_AndRejectsZero()
    {
        var product = NewProduct();

        product.ChangePrice(19.999m);

        Assert.Equal(20.00m, product.Price);
        Assert.Throws<DomainException>(() => product.ChangePrice(0));
    }

    [Fact]
    public void SetDetail_CreatesThenUpdatesSameDetail()
    {
        var product = NewProduct();

        product.SetDetail("опис", null);
        var first = product.Detail;
        product.SetDetail("інший опис", "Roasters Ltd");

        Assert.Same(first, product.Detail);
        Assert.Equal("інший опис", product.Detail!.Description);
        Assert.Equal("Roasters Ltd", product.Detail.Manufacturer);
    }
}
