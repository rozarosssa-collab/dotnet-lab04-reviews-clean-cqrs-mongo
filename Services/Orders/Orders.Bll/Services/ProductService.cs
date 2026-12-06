using AutoMapper;
using Microsoft.Extensions.Logging;
using Orders.Bll.Dto;
using Orders.Dal.Abstractions;
using Orders.Domain.Exceptions;
using Orders.Domain.Models;

namespace Orders.Bll.Services;

public sealed class ProductService : IProductService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IUnitOfWork uow, IMapper mapper, ILogger<ProductService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct = default) =>
        _mapper.Map<IReadOnlyList<ProductDto>>(await _uow.Products.GetAllAsync(ct));

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _uow.Products.GetByIdAsync(id, ct)
                      ?? throw new NotFoundException($"Product {id} not found");
        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto input, CancellationToken ct = default)
    {
        var id = await _uow.Products.AddAsync(_mapper.Map<Product>(input), ct);
        _logger.LogInformation("Product snapshot {ProductId} created", id);
        return await GetByIdAsync(id, ct);
    }

    public async Task UpdateAsync(int id, UpdateProductDto input, CancellationToken ct = default)
    {
        var product = _mapper.Map<Product>(input);
        product.Id = id;
        if (!await _uow.Products.UpdateAsync(product, ct))
            throw new NotFoundException($"Product {id} not found");
        _logger.LogInformation("Product snapshot {ProductId} updated", id);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        if (!await _uow.Products.DeleteAsync(id, ct))
            throw new NotFoundException($"Product {id} not found");
        _logger.LogInformation("Product snapshot {ProductId} deleted", id);
    }
}
