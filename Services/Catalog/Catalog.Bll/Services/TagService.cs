using AutoMapper;
using Catalog.Bll.Dto;
using Catalog.Dal.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Catalog.Bll.Services;

public sealed class TagService : ITagService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ILogger<TagService> _logger;

    public TagService(IUnitOfWork uow, IMapper mapper, ILogger<TagService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken ct = default)
        => _mapper.Map<List<TagDto>>(await _uow.Tags.GetAllAsync(ct));

    public async Task<TagDto> CreateAsync(CreateTagDto input, CancellationToken ct = default)
    {
        var name = input.Name.Trim();
        if (await _uow.Tags.ExistsByNameAsync(name, ct))
            throw new ConflictException($"Tag '{name}' already exists");

        var tag = new Tag(name);
        await _uow.Tags.AddAsync(tag, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Tag {TagId} created", tag.Id);
        return _mapper.Map<TagDto>(tag);
    }
}
