namespace Reviews.WebApi.Models;

public sealed record CreateReviewRequest(
    int ProductId,
    string ProductName,
    Guid CustomerId,
    string AuthorName,
    int Rating,
    string Text);

public sealed record UpdateReviewRequest(int Rating, string Text);

public sealed record AddCommentRequest(Guid CustomerId, string Text);

/// <summary>Параметри рядка запиту для списку відгуків.</summary>
public sealed record ReviewsListRequest(
    int? ProductId = null,
    string? Search = null,
    bool? IsPublished = null,
    int Page = 1,
    int PageSize = 20);
