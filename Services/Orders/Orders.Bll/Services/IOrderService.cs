using Orders.Bll.Dto;

namespace Orders.Bll.Services;

public interface IOrderService
{
    Task<OrderDto> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<OrderDto>> GetByCustomerAsync(Guid customerId, int skip, int take,
        CancellationToken ct = default);

    Task<OrderDto> CreateAsync(CreateOrderDto input, CancellationToken ct = default);

    /// <summary>Підтвердження + фіксація оплати: змінює дві таблиці в одній транзакції.</summary>
    Task ConfirmOrderAsync(int id, ConfirmOrderDto input, CancellationToken ct = default);

    Task CancelOrderAsync(int id, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
