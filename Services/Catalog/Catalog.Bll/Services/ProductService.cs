using AutoMapper;
using Catalog.Bll.Dto;
using Catalog.Bll.Mapping;
using Catalog.Bll.Specifications;
using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Catalog.Bll.Services;

public sealed class ProductService : IProductService
{
    public const int MaxPageSize = 100;

    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IUnitOfWork uow, IMapper mapper, ILogger<ProductService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<PagedResult<ProductDto>> GetListAsync(ProductQuery query, CancellationToken ct = default)
    {
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        // два запити в БД: підрахунок за фільтром і сама сторінка (OFFSET ... FETCH)
        var total = await _uow.Products.CountAsync(new ProductsFilterSpec(query), ct);
        var items = await _uow.Products.ListAsync(new ProductsPageSpec(query, pageSize), ct);

        return new PagedResult<ProductDto>(_mapper.Map<List<ProductDto>>(items), total, query.Page, pageSize);
    }

    public async Task<ProductDetailsDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _uow.Products.GetWithDetailsAsync(id, ct)
                      ?? throw new EntityNotFoundException(nameof(Product), id);
        return _mapper.Map<ProductDetailsDto>(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto input, CancellationToken ct = default)
    {
        // правила, яким потрібні дані з БД, перевіряє сервіс; правила самої сутності — сутність
        if (await _uow.Categories.GetByIdAsync(input.CategoryId, ct) is null)
            throw new ValidationException(nameof(input.CategoryId), $"Category {input.CategoryId} does not exist");

        if (await _uow.Products.ExistsBySkuAsync(input.Sku.Trim(), ct))
            throw new ConflictException($"Product with SKU '{input.Sku}' already exists");

        var product = new Product(input.Name, input.Sku, input.Price, input.CategoryId,
            RoastLevelText.Parse(input.RoastLevel));
        if (input.Description is not null || input.Manufacturer is not null)
            product.SetDetail(input.Description, input.Manufacturer);

        await _uow.Products.AddAsync(product, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Product {ProductId} created with SKU {Sku}", product.Id, product.Sku);
        return _mapper.Map<ProductDto>(product);
    }

    public async Task UpdateAsync(int id, UpdateProductDto input, CancellationToken ct = default)
    {
        var product = await _uow.Products.GetWithDetailsAsync(id, ct)
                      ?? throw new EntityNotFoundException(nameof(Product), id);

        if (product.CategoryId != input.CategoryId)
        {
            if (await _uow.Categories.GetByIdAsync(input.CategoryId, ct) is null)
                throw new ValidationException(nameof(input.CategoryId), $"Category {input.CategoryId} does not exist");
            product.MoveToCategory(input.CategoryId);
        }

        product.Rename(input.Name);
        product.ChangeRoastLevel(RoastLevelText.Parse(input.RoastLevel));
        product.SetDetail(input.Description, input.Manufacturer);

        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Product {ProductId} updated", id);
    }

    public async Task ChangePriceAsync(int id, ChangePriceDto input, CancellationToken ct = default)
    {
        var product = await GetTrackedAsync(id, ct);
        var old = product.Price;
        product.ChangePrice(input.Price);
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Product {ProductId} price changed from {OldPrice} to {NewPrice}", id, old, product.Price);
    }

    public async Task AddStockAsync(int id, StockChangeDto input, CancellationToken ct = default)
    {
        var product = await GetTrackedAsync(id, ct);
        product.AddStock(input.Quantity);
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Product {ProductId} stock increased by {Quantity}, now {Stock}",
            id, input.Quantity, product.StockQuantity);
    }

    public async Task RemoveStockAsync(int id, StockChangeDto input, CancellationToken ct = default)
    {
        var product = await GetTrackedAsync(id, ct);
        product.RemoveStock(input.Quantity);       // недостатній залишок: DomainException -> 409
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Product {ProductId} stock decreased by {Quantity}, now {Stock}",
            id, input.Quantity, product.StockQuantity);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await GetTrackedAsync(id, ct);
        product.MarkDeleted();
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Product {ProductId} deleted", id);
    }

    public async Task AssignTagAsync(int productId, int tagId, CancellationToken ct = default)
    {
        await GetTrackedAsync(productId, ct);
        if (await _uow.Tags.GetByIdAsync(tagId, ct) is null)
            throw new EntityNotFoundException(nameof(Tag), tagId);
        if (await _uow.ProductTags.FindAsync(productId, tagId, ct) is not null)
            throw new ConflictException($"Product {productId} already has tag {tagId}");

        await _uow.ProductTags.AddAsync(new ProductTag(productId, tagId), ct);
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Tag {TagId} assigned to product {ProductId}", tagId, productId);
    }

    public async Task RemoveTagAsync(int productId, int tagId, CancellationToken ct = default)
    {
        var link = await _uow.ProductTags.FindAsync(productId, tagId, ct)
                   ?? throw new EntityNotFoundException($"Product {productId} does not have tag {tagId}");
        _uow.ProductTags.Delete(link);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ProductDto>> GetLowStockAsync(int threshold, CancellationToken ct = default)
    {
        // друга специфікація проходить через той самий WithSpecification, репозиторій не змінюється
        var items = await _uow.Products.ListAsync(new LowStockProductsSpec(threshold), ct);
        return _mapper.Map<List<ProductDto>>(items);
    }

    public async Task<IReadOnlyList<ProductDto>> GetRecentlyTaggedAsync(string tagName, DateTime since,
        CancellationToken ct = default)
    {
        var items = await _uow.ProductTags.GetRecentlyTaggedAsync(tagName, since, ct);
        return _mapper.Map<List<ProductDto>>(items);
    }

    private async Task<Product> GetTrackedAsync(int id, CancellationToken ct)
        => await _uow.Products.GetByIdAsync(id, ct) ?? throw new EntityNotFoundException(nameof(Product), id);
}
