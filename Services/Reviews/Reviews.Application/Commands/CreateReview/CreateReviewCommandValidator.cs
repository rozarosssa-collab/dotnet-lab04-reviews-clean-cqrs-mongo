using FluentValidation;
using Reviews.Domain.Entities;
using Reviews.Domain.Interfaces;
using Reviews.Domain.ValueObjects;

namespace Reviews.Application.Commands.CreateReview;

public sealed class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator(IReviewRepository reviews)
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.ProductName).NotEmpty().MaximumLength(Review.MaxProductNameLength);
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.AuthorName).NotEmpty().MaximumLength(Author.MaxDisplayNameLength);
        RuleFor(x => x.Rating).InclusiveBetween(Rating.Min, Rating.Max);
        RuleFor(x => x.Text).NotEmpty().MaximumLength(Review.MaxTextLength);

        // асинхронне правило із запитом до MongoDB: один відгук від покупця на товар;
        // від гонитви двох запитів захищає унікальний індекс (тоді відповідь буде 409)
        RuleFor(x => x)
            .MustAsync(async (cmd, ct) => !await reviews.ExistsAsync(cmd.ProductId, cmd.CustomerId, ct))
            .WithMessage("You have already reviewed this product")
            .WithName(nameof(CreateReviewCommand.ProductId))
            .When(x => x.ProductId > 0 && x.CustomerId != Guid.Empty);
    }
}
