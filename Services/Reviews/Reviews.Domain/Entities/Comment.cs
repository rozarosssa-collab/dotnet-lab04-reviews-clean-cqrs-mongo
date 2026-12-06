using Reviews.Domain.Exceptions;

namespace Reviews.Domain.Entities;

/// <summary>
/// Коментар до відгуку. Не є окремим документом: лежить усередині масиву comments відгуку,
/// бо завжди читається разом із ним.
/// </summary>
public sealed class Comment
{
    public const int MaxTextLength = 1000;

    public Guid CustomerId { get; private set; }
    public string Text { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Comment(Guid customerId, string text, DateTime createdAt)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Comment CustomerId is required");
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Comment text is required");
        if (text.Trim().Length > MaxTextLength)
            throw new DomainException($"Comment text must not exceed {MaxTextLength} characters");

        CustomerId = customerId;
        Text = text.Trim();
        CreatedAt = createdAt;
    }
}
