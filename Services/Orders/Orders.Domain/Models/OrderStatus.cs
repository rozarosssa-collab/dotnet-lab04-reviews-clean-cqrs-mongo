namespace Orders.Domain.Models;

/// <summary>
/// Життєвий цикл замовлення. Числові значення зберігаються в стовпці Orders.Status
/// (CHECK Status BETWEEN 0 AND 4), тому змінювати їх не можна.
/// </summary>
public enum OrderStatus
{
    Created = 0,
    AwaitingStock = 1,
    Confirmed = 2,
    Shipped = 3,
    Cancelled = 4
}
