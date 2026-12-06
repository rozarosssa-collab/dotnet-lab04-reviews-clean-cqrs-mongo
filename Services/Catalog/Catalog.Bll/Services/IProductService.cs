using Catalog.Bll.Dto;

namespace Catalog.Bll.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetListAsync(ProductQuery query, CancellationToken ct = default);
    Task<ProductDetailsDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProductDto> CreateAsync(CreateProductDto input, CancellationToken ct = default);
    Task UpdateAsync(int id, UpdateProductDto input, CancellationToken ct = default);
    Task ChangePriceAsync(int id, ChangePriceDto input, CancellationToken ct = default);
    Task AddStockAsync(int id, StockChangeDto input, CancellationToken ct = default);
    Task RemoveStockAsync(int id, StockChangeDto input, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);

    Task AssignTagAsync(int productId, int tagId, CancellationToken ct = default);
    Task RemoveTagAsync(int productId, int tagId, CancellationToken ct = default);

    Task<IReadOnlyList<ProductDto>> GetLowStockAsync(int threshold, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDto>> GetRecentlyTaggedAsync(string tagName, DateTime since,
        CancellationToken ct = default);
}
