using FluentValidation;
using MediatR;
using MongoDB.Bson;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Services;
using Reviews.Application.Common.Validation;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.Interfaces;

namespace Reviews.Application.Commands.PublishReview;

public sealed record PublishReviewCommand(string Id) : ICommand;

public sealed class PublishReviewCommandHandler(IReviewRepository reviews, ProductStatsUpdater stats)
    : IRequestHandler<PublishReviewCommand>
{
    public async Task Handle(PublishReviewCommand cmd, CancellationToken ct)
    {
        var review = await reviews.GetByIdAsync(ObjectId.Parse(cmd.Id), ct)
                     ?? throw new NotFoundException(nameof(Review), cmd.Id);

        review.Publish();
        await reviews.UpdateAsync(review, ct);
        await stats.RefreshAsync(review.ProductId, review.ProductName, ct);
    }
}

public sealed class PublishReviewCommandValidator : AbstractValidator<PublishReviewCommand>
{
    public PublishReviewCommandValidator() => RuleFor(x => x.Id).MustBeObjectId();
}
