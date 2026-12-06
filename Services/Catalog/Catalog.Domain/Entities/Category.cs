using Catalog.Domain.Exceptions;

namespace Catalog.Domain.Entities;

public class Category
{
    public const int NameMaxLength = 100;

    public int Id { get; private set; }
    public string Name { get; private set; } = "";

    /// <summary>Зв'язок 1:N: у категорії багато товарів.</summary>
    public List<Product> Products { get; } = new();

    private Category() { }                 // для EF Core

    public Category(string name) => Rename(name);

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Category name must not be empty");
        if (name.Length > NameMaxLength)
            throw new DomainException($"Category name must be at most {NameMaxLength} characters");
        Name = name.Trim();
    }
}
