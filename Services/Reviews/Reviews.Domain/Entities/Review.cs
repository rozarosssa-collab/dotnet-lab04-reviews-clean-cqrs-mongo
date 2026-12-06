using Reviews.Domain.Common;
using Reviews.Domain.Exceptions;
using Reviews.Domain.ValueObjects;

namespace Reviews.Domain.Entities;

public sealed class Review : BaseEntity
{
    public const int MaxTextLength = 2000;
    public const int MaxProductNameLength = 200;

    // вкладений масив comments. Поле не readonly: MongoDB-драйвер не заповнює readonly-поля
    // під час десеріалізації, і коментарі губилися б при кожному читанні відгуку.
    private List<Comment> _comments = new();

    private Review() { }                                // для десеріалізації

    public Review(int productId, string productName, Author author, Rating rating, string text,
                  bool isVerifiedPurchase = false)
    {
        if (productId <= 0)
            throw new DomainException("ProductId must be positive");
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("ProductName is required");
        if (productName.Trim().Length > MaxProductNameLength)
            throw new DomainException($"ProductName must not exceed {MaxProductNameLength} characters");

        ProductId = productId;
        ProductName = productName.Trim();
        Author = author ?? throw new DomainException("Author is required");
        Rating = rating ?? throw new DomainException("Rating is required");
        Text = NormalizeText(text);
        IsVerifiedPurchase = isVerifiedPurchase;
    }

    /// <summary>Посилання на товар каталогу: бази різні, тож це звичайне поле без зовнішнього ключа.</summary>
    public int ProductId { get; private set; }

    /// <summary>Денормалізований знімок назви товару на момент створення відгуку.</summary>
    public string ProductName { get; private set; } = "";

    public Author Author { get; private set; } = null!;
    public Rating Rating { get; private set; } = null!;
    public string Text { get; private set; } = "";
    public bool IsPublished { get; private set; }
    public bool IsVerifiedPurchase { get; private set; }

    public IReadOnlyCollection<Comment> Comments => _comments.AsReadOnly();

    public void Edit(Rating rating, string text)
    {
        Rating = rating ?? throw new DomainException("Rating is required");
        Text = NormalizeText(text);
        Touch();
    }

    public void Publish()
    {
        if (IsPublished)
            throw new DomainException("Review is already published");

        IsPublished = true;
        Touch();
    }

    public void AddComment(Guid customerId, string text)
    {
        _comments.Add(new Comment(customerId, text, DateTime.UtcNow));
        Touch();
    }

    private static string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException("Review text is required");
        if (text.Trim().Length > MaxTextLength)
            throw new DomainException($"Review text must not exceed {MaxTextLength} characters");

        return text.Trim();
    }
}
