namespace Orders.Domain.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }

    /// <summary>Назва товару на момент замовлення — знімок, а не посилання на каталог.</summary>
    public string ProductName { get; set; } = "";

    /// <summary>Ціна за одиницю на момент замовлення (теж знімок).</summary>
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
