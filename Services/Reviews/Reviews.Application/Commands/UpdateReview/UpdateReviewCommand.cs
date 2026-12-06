using MediatR;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Services;
using Reviews.Application.Dto;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.Interfaces;
using Reviews.Domain.ValueObjects;
using MongoDB.Bson;
using AutoMapper;

namespace Reviews.Application.Commands.UpdateReview;

/// <param name="ExpectedVersion">Версія, яку клієнт бачив (заголовок If-Match); null — не перевіряти.</param>
public sealed record UpdateReviewCommand(string Id, int? ExpectedVersion, int Rating, string Text)
    : ICommand<ReviewDetailsDto>;

public sealed class UpdateReviewCommandHandler(
    IReviewRepository reviews, ProductStatsUpdater stats, IMapper mapper)
    : IRequestHandler<UpdateReviewCommand, ReviewDetailsDto>
{
    public async Task<ReviewDetailsDto> Handle(UpdateReviewCommand cmd, CancellationToken ct)
    {
        var review = await reviews.GetByIdAsync(ObjectId.Parse(cmd.Id), ct)
                     ?? throw new NotFoundException(nameof(Review), cmd.Id);

        if (cmd.ExpectedVersion is { } expected && expected != review.Version)
            throw new ConflictException(
                $"Review {cmd.Id} was modified: expected version {expected}, current version {review.Version}");

        review.Edit(new Rating(cmd.Rating), cmd.Text);
        await reviews.UpdateAsync(review, ct);      // перевіряє версію ще раз — на випадок гонитви

        if (review.IsPublished)
            await stats.RefreshAsync(review.ProductId, review.ProductName, ct);

        return mapper.Map<ReviewDetailsDto>(review);
    }
}
