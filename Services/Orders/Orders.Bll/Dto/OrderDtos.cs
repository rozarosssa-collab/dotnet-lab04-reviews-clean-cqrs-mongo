using System.ComponentModel.DataAnnotations;
using Orders.Bll.Validation;

namespace Orders.Bll.Dto;

// ---------- вхідні контракти (базова валідація DataAnnotations — на рівні API) ----------

public class CreateOrderDto
{
    [NotEmptyGuid]
    public Guid CustomerId { get; set; }

    [Required, MinLength(1), MaxLength(100)]
    public List<CreateOrderItemDto> Items { get; set; } = new();
}

public class CreateOrderItemDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}

public class ConfirmOrderDto
{
    /// <summary>Card, Cash або Transfer. Допустимі значення перевіряє BLL.</summary>
    [Required, StringLength(32, MinimumLength = 1)]
    public string PaymentMethod { get; set; } = "";
}

// ---------- вихідні контракти ----------

public record OrderItemDto(int ProductId, string ProductName, decimal UnitPrice, int Quantity);

public record OrderDto(
    int Id,
    Guid CustomerId,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<OrderItemDto> Items);

public record PaymentDto(int OrderId, string Method, DateTime? PaidAt, decimal Amount);
