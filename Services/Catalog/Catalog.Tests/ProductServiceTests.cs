using AutoMapper;
using Catalog.Bll.Dto;
using Catalog.Bll.Mapping;
using Catalog.Bll.Services;
using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Catalog.Tests;

public class ProductServiceTests
{
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly ITagRepository _tags = Substitute.For<ITagRepository>();
    private readonly IProductTagRepository _productTags = Substitute.For<IProductTagRepository>();
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        _uow.Products.Returns(_products);
        _uow.Categories.Returns(_categories);
        _uow.Tags.Returns(_tags);
        _uow.ProductTags.Returns(_productTags);

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<CatalogProfile>(),
            NullLoggerFactory.Instance).CreateMapper();
        _sut = new ProductService(_uow, mapper, NullLogger<ProductService>.Instance);
    }

    private static CreateProductDto Input() => new()
    {
        Name = "Кава", Sku = "COF-1", Price = 100, CategoryId = 2, RoastLevel = "dark"
    };

    [Fact]
    public async Task Create_DuplicateSku_ThrowsConflict_AndSavesNothing()
    {
        _categories.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(new Category("Кава"));
        _products.ExistsBySkuAsync("COF-1", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(Input()));

        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_UnknownCategory_ThrowsValidationWithFieldName()
    {
        _categories.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns((Category?)null);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(Input()));

        Assert.Contains("CategoryId", ex.Errors.Keys);
    }

    [Fact]
    public async Task Create_Valid_AddsProduct_SavesOnce_AndMapsResult()
    {
        _categories.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(new Category("Кава"));

        var dto = await _sut.CreateAsync(Input());

        await _products.Received(1).AddAsync(Arg.Is<Product>(p => p!.Sku == "COF-1" && p.Price == 100),
            Arg.Any<CancellationToken>());
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Equal("COF-1", dto.Sku);
        Assert.Equal("dark", dto.RoastLevel);
    }

    [Fact]
    public async Task GetById_UnknownProduct_ThrowsNotFound()
    {
        _products.GetWithDetailsAsync(7, Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _sut.GetByIdAsync(7));
    }

    [Fact]
    public async Task RemoveStock_MoreThanAvailable_ThrowsDomainException_AndDoesNotSave()
    {
        var product = new Product("Кава", "COF-1", 10, 2);
        product.AddStock(1);
        _products.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<DomainException>(() => _sut.RemoveStockAsync(1, new StockChangeDto { Quantity = 5 }));

        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignTag_AlreadyAssigned_ThrowsConflict()
    {
        _products.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(new Product("Кава", "COF-1", 10, 2));
        _tags.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(new Tag("новинка"));
        _productTags.FindAsync(1, 3, Arg.Any<CancellationToken>()).Returns(new ProductTag(1, 3));

        await Assert.ThrowsAsync<ConflictException>(() => _sut.AssignTagAsync(1, 3));
    }

    [Fact]
    public async Task GetList_ClampsPageSize_AndReturnsMetadata()
    {
        _products.CountAsync(Arg.Any<Ardalis.Specification.ISpecification<Product>>(), Arg.Any<CancellationToken>()).Returns(250);
        _products.ListAsync(Arg.Any<Ardalis.Specification.ISpecification<Product>>(), Arg.Any<CancellationToken>())
            .Returns(new List<Product>());

        var page = await _sut.GetListAsync(new ProductQuery(Page: 2, PageSize: 5000));

        Assert.Equal(100, page.PageSize);
        Assert.Equal(250, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.True(page.HasNext);
        Assert.True(page.HasPrevious);
    }
}
