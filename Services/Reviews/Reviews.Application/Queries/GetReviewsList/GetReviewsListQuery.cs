using FluentValidation;
using MediatR;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Models;
using Reviews.Application.Dto;

namespace Reviews.Application.Queries.GetReviewsList;

/// <param name="Search">Повнотекстовий пошук по тексту відгуку (text-індекс).</param>
public sealed record GetReviewsListQuery(
    int? ProductId = null,
    string? Search = null,
    bool? IsPublished = null,
    int Page = 1,
    int PageSize = GetReviewsListQuery.DefaultPageSize) : IQuery<PagedResult<ReviewDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class GetReviewsListQueryHandler(IReviewQueries queries)
    : IRequestHandler<GetReviewsListQuery, PagedResult<ReviewDto>>
{
    public Task<PagedResult<ReviewDto>> Handle(GetReviewsListQuery q, CancellationToken ct) =>
        queries.GetListAsync(q.ProductId, q.Search?.Trim(), q.IsPublished, q.Page, q.PageSize, ct);
}

public sealed class GetReviewsListQueryValidator : AbstractValidator<GetReviewsListQuery>
{
    public GetReviewsListQueryValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0).When(x => x.ProductId.HasValue);
        RuleFor(x => x.Search).MaximumLength(200);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, GetReviewsListQuery.MaxPageSize);
    }
}
