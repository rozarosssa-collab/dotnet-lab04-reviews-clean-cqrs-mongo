using FluentValidation;
using MediatR;
using MongoDB.Bson;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Services;
using Reviews.Application.Common.Validation;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.Interfaces;

namespace Reviews.Application.Commands.DeleteReview;

public sealed record DeleteReviewCommand(string Id) : ICommand;

public sealed class DeleteReviewCommandHandler(IReviewRepository reviews, ProductStatsUpdater stats)
    : IRequestHandler<DeleteReviewCommand>
{
    public async Task Handle(DeleteReviewCommand cmd, CancellationToken ct)
    {
        var id = ObjectId.Parse(cmd.Id);
        var review = await reviews.GetByIdAsync(id, ct)
                     ?? throw new NotFoundException(nameof(Review), cmd.Id);

        if (!await reviews.DeleteAsync(id, ct))
            throw new NotFoundException(nameof(Review), cmd.Id);     // видалили між читанням і видаленням

        if (review.IsPublished)
            await stats.RefreshAsync(review.ProductId, review.ProductName, ct);
    }
}

public sealed class DeleteReviewCommandValidator : AbstractValidator<DeleteReviewCommand>
{
    public DeleteReviewCommandValidator() => RuleFor(x => x.Id).MustBeObjectId();
}
