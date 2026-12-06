using Orders.Domain.Models;

namespace Orders.Dal.Abstractions;

public interface IOrderRepository : IGenericRepository<Order>
{
    /// <summary>Замовлення разом із позиціями одним запитом (JOIN).</summary>
    Task<Order?> GetWithItemsAsync(int orderId, CancellationToken ct = default);

    Task<IReadOnlyList<Order>> GetByCustomerAsync(Guid customerId, int skip, int take,
        CancellationToken ct = default);

    Task AddItemAsync(OrderItem item, CancellationToken ct = default);

    Task UpdateTotalAsync(int orderId, decimal totalAmount, CancellationToken ct = default);

    /// <summary>
    /// Виклик usp_ChangeOrderStatus. Процедура сама перевіряє, чи допустимий перехід;
    /// помилки 50002/50003 перетворюються на NotFoundException/BusinessConflictException.
    /// </summary>
    Task ChangeStatusAsync(int orderId, OrderStatus newStatus, CancellationToken ct = default);
}
