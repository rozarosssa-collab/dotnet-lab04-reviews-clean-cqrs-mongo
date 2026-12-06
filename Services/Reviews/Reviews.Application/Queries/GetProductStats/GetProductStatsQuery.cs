using FluentValidation;
using MediatR;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Dto;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;

namespace Reviews.Application.Queries.GetProductStats;

public sealed record GetProductStatsQuery(int ProductId) : IQuery<ProductStatsDto>;

public sealed class GetProductStatsQueryHandler(IReviewQueries queries)
    : IRequestHandler<GetProductStatsQuery, ProductStatsDto>
{
    public async Task<ProductStatsDto> Handle(GetProductStatsQuery q, CancellationToken ct) =>
        await queries.GetProductStatsAsync(q.ProductId, ct)
        ?? throw new NotFoundException(nameof(ProductStats), q.ProductId);
}

public sealed class GetProductStatsQueryValidator : AbstractValidator<GetProductStatsQuery>
{
    public GetProductStatsQueryValidator() => RuleFor(x => x.ProductId).GreaterThan(0);
}
