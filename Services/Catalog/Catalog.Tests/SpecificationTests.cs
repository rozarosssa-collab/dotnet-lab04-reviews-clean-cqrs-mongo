using Ardalis.Specification;
using Catalog.Bll.Dto;
using Catalog.Bll.Specifications;
using Catalog.Domain.Entities;

namespace Catalog.Tests;

/// <summary>Специфікація не залежить від EF, тож перевіряється на звичайній колекції в пам'яті.</summary>
public class SpecificationTests
{
    private static List<Product> Sample() => new()
    {
        new Product("Альфа", "A-1", 300, 1),
        new Product("Бета", "B-1", 100, 2),
        new Product("Гамма", "G-1", 200, 2),
        new Product("Дельта", "D-1", 400, 2),
        new Product("Альфа-Мінус", "A-2", 50, 1),
    };

    [Fact]
    public void FilterSpec_AppliesSearchPriceRangeAndCategory()
    {
        var q = new ProductQuery(MinPrice: 100, MaxPrice: 300, CategoryId: 2);

        var result = new ProductsFilterSpec(q).Evaluate(Sample()).ToList();

        Assert.Equal(new[] { "B-1", "G-1" }, result.Select(p => p.Sku).OrderBy(s => s));
    }

    [Fact]
    public void FilterSpec_SearchMatchesNamePart()
    {
        var result = new ProductsFilterSpec(new ProductQuery(Search: "Альфа")).Evaluate(Sample()).ToList();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void PageSpec_SortsByPriceDescendingAndTakesRequestedPage()
    {
        var q = new ProductQuery(Page: 2, PageSize: 2, SortBy: "price", SortDir: "desc");

        var result = new ProductsPageSpec(q, 2).Evaluate(Sample()).ToList();

        // за ціною спадно: 400, 300 | 200, 100 | 50 -> друга сторінка
        Assert.Equal(new[] { "G-1", "B-1" }, result.Select(p => p.Sku));
    }

    [Fact]
    public void PageSpec_UnknownSortFieldFallsBackToName()
    {
        var result = new ProductsPageSpec(new ProductQuery(SortBy: "whatever"), 10).Evaluate(Sample()).ToList();

        Assert.Equal(result.OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => p.Sku), result.Select(p => p.Sku));
    }

    [Fact]
    public void LowStockSpec_ReturnsOnlyProductsUnderThreshold_SmallestFirst()
    {
        var products = Sample();
        products[0].AddStock(2);
        products[1].AddStock(50);
        products[2].AddStock(5);

        var result = new LowStockProductsSpec(5).Evaluate(products).ToList();

        Assert.Equal(new[] { "D-1", "A-2", "A-1", "G-1" }.Length, result.Count);
        Assert.DoesNotContain(result, p => p.Sku == "B-1");
        Assert.True(result.Zip(result.Skip(1)).All(pair => pair.First.StockQuantity <= pair.Second.StockQuantity));
    }
}
