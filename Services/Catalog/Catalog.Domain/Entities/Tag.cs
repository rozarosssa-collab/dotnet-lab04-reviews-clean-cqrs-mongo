using Catalog.Domain.Exceptions;

namespace Catalog.Domain.Entities;

public class Tag
{
    public const int NameMaxLength = 50;

    public int Id { get; private set; }
    public string Name { get; private set; } = "";

    public List<ProductTag> ProductTags { get; } = new();

    private Tag() { }

    public Tag(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Tag name must not be empty");
        if (name.Length > NameMaxLength)
            throw new DomainException($"Tag name must be at most {NameMaxLength} characters");
        Name = name.Trim();
    }
}
