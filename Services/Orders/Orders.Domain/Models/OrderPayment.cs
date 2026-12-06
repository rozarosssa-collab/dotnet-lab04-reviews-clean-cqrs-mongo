namespace Orders.Domain.Models;

/// <summary>Оплата замовлення (зв'язок 1:1 — OrderId одночасно первинний і зовнішній ключ).</summary>
public class OrderPayment
{
    public int OrderId { get; set; }
    public string Method { get; set; } = "";
    public DateTime? PaidAt { get; set; }
    public decimal Amount { get; set; }
}
