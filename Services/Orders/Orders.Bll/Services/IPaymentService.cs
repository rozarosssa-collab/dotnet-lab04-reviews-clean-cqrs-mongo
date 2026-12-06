using Orders.Bll.Dto;

namespace Orders.Bll.Services;

public interface IPaymentService
{
    Task<PaymentDto> GetByOrderIdAsync(int orderId, CancellationToken ct = default);
}
