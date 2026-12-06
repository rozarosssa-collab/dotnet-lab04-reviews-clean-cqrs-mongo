namespace Catalog.Domain.Entities;

/// <summary>
/// Явна проміжна сутність зв'язку M:N між товаром і міткою. Власне поле AddedAt (коли
/// мітку додали) не вдалося б зберегти в автоматичному M:N без цієї сутності.
/// Первинний ключ — складений (ProductId, TagId).
/// </summary>
public class ProductTag
{
    public int ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    public int TagId { get; private set; }
    public Tag Tag { get; private set; } = null!;

    public DateTime AddedAt { get; private set; }

    private ProductTag() { }

    public ProductTag(int productId, int tagId)
    {
        ProductId = productId;
        TagId = tagId;
        AddedAt = DateTime.UtcNow;
    }
}
