using Orders.Bll.Dto;

namespace Orders.Bll.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct = default);
    Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProductDto> CreateAsync(CreateProductDto input, CancellationToken ct = default);
    Task UpdateAsync(int id, UpdateProductDto input, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
