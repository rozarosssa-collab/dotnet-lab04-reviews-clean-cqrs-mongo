namespace Reviews.Application.Dto;

/// <summary>Рядок списку відгуків: без самих коментарів, лише їх кількість.</summary>
public sealed record ReviewDto(
    string Id,
    int ProductId,
    string ProductName,
    Guid CustomerId,
    string AuthorName,
    int Rating,
    string Text,
    bool IsPublished,
    bool IsVerifiedPurchase,
    int CommentsCount,
    int Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>Один відгук разом із вкладеними коментарами.</summary>
public sealed record ReviewDetailsDto(
    string Id,
    int ProductId,
    string ProductName,
    Guid CustomerId,
    string AuthorName,
    int Rating,
    string Text,
    bool IsPublished,
    bool IsVerifiedPurchase,
    int Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<CommentDto> Comments);

public sealed record CommentDto(Guid CustomerId, string Text, DateTime CreatedAt);

public sealed record ProductStatsDto(int ProductId, string ProductName, double AverageRating, int ReviewCount);
