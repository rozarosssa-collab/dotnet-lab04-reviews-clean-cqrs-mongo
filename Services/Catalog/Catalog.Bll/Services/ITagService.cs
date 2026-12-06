using Catalog.Bll.Dto;

namespace Catalog.Bll.Services;

public interface ITagService
{
    Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken ct = default);
    Task<TagDto> CreateAsync(CreateTagDto input, CancellationToken ct = default);
}
