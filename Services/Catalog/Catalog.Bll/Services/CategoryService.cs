using AutoMapper;
using Catalog.Bll.Dto;
using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Catalog.Bll.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(IUnitOfWork uow, IMapper mapper, ILogger<CategoryService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
        => _mapper.Map<List<CategoryDto>>(await _uow.Categories.GetAllAsync(ct));

    public async Task<CategoryWithProductsDto> GetWithProductsAsync(int id, CancellationToken ct = default)
    {
        var category = await _uow.Categories.GetWithProductsAsync(id, ct)
                       ?? throw new EntityNotFoundException(nameof(Category), id);
        return _mapper.Map<CategoryWithProductsDto>(category);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryDto input, CancellationToken ct = default)
    {
        var name = input.Name.Trim();
        if (await _uow.Categories.ExistsByNameAsync(name, ct))
            throw new ConflictException($"Category '{name}' already exists");

        var category = new Category(name);
        await _uow.Categories.AddAsync(category, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Category {CategoryId} created", category.Id);
        return _mapper.Map<CategoryDto>(category);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await _uow.Categories.GetWithProductsAsync(id, ct)
                       ?? throw new EntityNotFoundException(nameof(Category), id);
        if (category.Products.Count > 0)
            throw new ConflictException($"Category {id} contains {category.Products.Count} product(s) and cannot be deleted");

        _uow.Categories.Delete(category);
        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("Category {CategoryId} deleted", id);
    }
}
