using Orders.Domain.Models;

namespace Orders.Dal.Abstractions;

/// <summary>
/// Свідомо НЕ успадковує IGenericRepository: ключ оплати — це OrderId (1:1 із замовленням),
/// а не власний ідентифікатор, тож узагальнений контракт тут не пасує.
/// </summary>
public interface IPaymentRepository
{
    Task<OrderPayment?> GetByOrderIdAsync(int orderId, CancellationToken ct = default);
    Task AddAsync(OrderPayment payment, CancellationToken ct = default);
}
