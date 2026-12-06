using Reviews.Domain.Common;
using Reviews.Domain.Exceptions;

namespace Reviews.Domain.ValueObjects;

/// <summary>Автор відгуку або коментаря; у документі лежить вкладеним об'єктом author.</summary>
public sealed class Author : ValueObject
{
    public const int MaxDisplayNameLength = 100;

    public Guid CustomerId { get; }
    public string DisplayName { get; }

    public Author(Guid customerId, string displayName)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Author CustomerId is required");
        if (string.IsNullOrWhiteSpace(displayName))
            throw new DomainException("Author DisplayName is required");
        if (displayName.Trim().Length > MaxDisplayNameLength)
            throw new DomainException($"Author DisplayName must not exceed {MaxDisplayNameLength} characters");

        CustomerId = customerId;
        DisplayName = displayName.Trim();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return CustomerId;
        yield return DisplayName;
    }
}
