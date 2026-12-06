using Catalog.Bll.Dto;

namespace Catalog.Bll.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryWithProductsDto> GetWithProductsAsync(int id, CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CreateCategoryDto input, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
