using FluentValidation;
using MediatR;
using MongoDB.Bson;
using Reviews.Application.Common.Interfaces;
using Reviews.Application.Common.Validation;
using Reviews.Domain.Entities;
using Reviews.Domain.Exceptions;
using Reviews.Domain.Interfaces;

namespace Reviews.Application.Commands.AddComment;

public sealed record AddCommentCommand(string ReviewId, Guid CustomerId, string Text) : ICommand;

public sealed class AddCommentCommandHandler(IReviewRepository reviews) : IRequestHandler<AddCommentCommand>
{
    public async Task Handle(AddCommentCommand cmd, CancellationToken ct)
    {
        var review = await reviews.GetByIdAsync(ObjectId.Parse(cmd.ReviewId), ct)
                     ?? throw new NotFoundException(nameof(Review), cmd.ReviewId);

        review.AddComment(cmd.CustomerId, cmd.Text);
        await reviews.UpdateAsync(review, ct);
    }
}

public sealed class AddCommentCommandValidator : AbstractValidator<AddCommentCommand>
{
    public AddCommentCommandValidator()
    {
        RuleFor(x => x.ReviewId).MustBeObjectId();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Text).NotEmpty().MaximumLength(Comment.MaxTextLength);
    }
}
