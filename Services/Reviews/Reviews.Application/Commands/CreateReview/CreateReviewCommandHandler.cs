using MediatR;
using Reviews.Domain.Entities;
using Reviews.Domain.Interfaces;
using Reviews.Domain.ValueObjects;

namespace Reviews.Application.Commands.CreateReview;

public sealed class CreateReviewCommandHandler(IReviewRepository reviews)
    : IRequestHandler<CreateReviewCommand, string>
{
    public async Task<string> Handle(CreateReviewCommand cmd, CancellationToken ct)
    {
        var review = new Review(
            cmd.ProductId,
            cmd.ProductName,
            new Author(cmd.CustomerId, cmd.AuthorName),
            new Rating(cmd.Rating),
            cmd.Text);

        await reviews.AddAsync(review, ct);
        return review.Id.ToString();
    }
}
