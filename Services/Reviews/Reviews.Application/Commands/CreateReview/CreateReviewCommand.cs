using Reviews.Application.Common.Interfaces;

namespace Reviews.Application.Commands.CreateReview;

/// <summary>Повертає рядкове представлення ObjectId створеного відгуку.</summary>
public sealed record CreateReviewCommand(
    int ProductId,
    string ProductName,
    Guid CustomerId,
    string AuthorName,
    int Rating,
    string Text) : ICommand<string>;
