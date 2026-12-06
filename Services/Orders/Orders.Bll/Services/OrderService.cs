using System.Data;
using AutoMapper;
using Microsoft.Extensions.Logging;
using Orders.Bll.Dto;
using Orders.Dal.Abstractions;
using Orders.Domain.Constants;
using Orders.Domain.Exceptions;
using Orders.Domain.Models;

namespace Orders.Bll.Services;

public sealed class OrderService : IOrderService
{
    private const int MaxPageSize = 100;

    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly TimeProvider _time;
    private readonly ILogger<OrderService> _logger;

    public OrderService(IUnitOfWork uow, IMapper mapper, TimeProvider time, ILogger<OrderService> logger)
    {
        _uow = uow;
        _mapper = mapper;
        _time = time;
        _logger = logger;
    }

    public async Task<OrderDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var order = await _uow.Orders.GetWithItemsAsync(id, ct)
                    ?? throw new NotFoundException($"Order {id} not found");
        return _mapper.Map<OrderDto>(order);
    }

    public async Task<IReadOnlyList<OrderDto>> GetByCustomerAsync(Guid customerId, int skip, int take,
        CancellationToken ct = default)
    {
        if (customerId == Guid.Empty)
            throw new ValidationException("Customer id must be specified");
        if (skip < 0)
            throw new ValidationException("Skip must not be negative");
        if (take is < 1 or > MaxPageSize)
            throw new ValidationException($"Take must be between 1 and {MaxPageSize}");

        var orders = await _uow.Orders.GetByCustomerAsync(customerId, skip, take, ct);
        return _mapper.Map<IReadOnlyList<OrderDto>>(orders);
    }

    /// <summary>
    /// Заголовок і позиції записуються в одній транзакції. Товар перевіряється вже після
    /// вставки заголовка, тож невідомий товар у будь-якій позиції відкочує й заголовок.
    /// </summary>
    public async Task<OrderDto> CreateAsync(CreateOrderDto input, CancellationToken ct = default)
    {
        if (input.CustomerId == Guid.Empty)
            throw new ValidationException("Customer id must be specified");
        if (input.Items.Count == 0)
            throw new ValidationException("Order must contain at least one item");

        await _uow.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var orderId = await _uow.Orders.AddAsync(
                new Order { CustomerId = input.CustomerId, Status = OrderStatus.Created }, ct);

            decimal total = 0;
            foreach (var line in input.Items)
            {
                // назва й ціна беруться з таблиці товарів і фіксуються в позиції як знімок
                var product = await _uow.Products.GetByIdAsync(line.ProductId, ct)
                              ?? throw new ValidationException($"Product {line.ProductId} does not exist");

                await _uow.Orders.AddItemAsync(new OrderItem
                {
                    OrderId = orderId,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = line.Quantity
                }, ct);

                total += product.Price * line.Quantity;
            }

            await _uow.Orders.UpdateTotalAsync(orderId, total, ct);

            var created = await _uow.Orders.GetWithItemsAsync(orderId, ct)
                          ?? throw new InvalidOperationException($"Order {orderId} disappeared after insert");

            await _uow.CommitAsync(ct);

            _logger.LogInformation("Order {OrderId} created for customer {CustomerId}: {ItemCount} items, total {Total}",
                orderId, input.CustomerId, input.Items.Count, total);

            return _mapper.Map<OrderDto>(created);
        }
        catch (Exception ex)
        {
            await _uow.RollbackAsync(CancellationToken.None);
            _logger.LogWarning("Order for customer {CustomerId} was rolled back: {Reason}",
                input.CustomerId, ex.GetType().Name);
            throw;
        }
    }

    /// <summary>
    /// Транзакційна операція: статус замовлення й запис про оплату змінюються разом.
    /// Якщо оплату не вдалося записати, статус повертається назад.
    /// </summary>
    public async Task ConfirmOrderAsync(int id, ConfirmOrderDto input, CancellationToken ct = default)
    {
        if (!PaymentMethods.IsKnown(input.PaymentMethod))
            throw new ValidationException(
                $"Unknown payment method '{input.PaymentMethod}'. Allowed: {string.Join(", ", PaymentMethods.All)}");

        await _uow.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            var order = await _uow.Orders.GetWithItemsAsync(id, ct)
                        ?? throw new NotFoundException($"Order {id} not found");

            if (order.Items.Count == 0)
                throw new BusinessConflictException($"Order {id} has no items");

            if (order.Status is not (OrderStatus.Created or OrderStatus.AwaitingStock))
                throw new BusinessConflictException($"Order {id} is {order.Status} and cannot be confirmed");

            // допустимість кожного переходу ще раз перевіряє процедура usp_ChangeOrderStatus
            if (order.Status == OrderStatus.Created)
                await _uow.Orders.ChangeStatusAsync(id, OrderStatus.AwaitingStock, ct);

            await _uow.Orders.ChangeStatusAsync(id, OrderStatus.Confirmed, ct);

            await _uow.Payments.AddAsync(new OrderPayment
            {
                OrderId = id,
                Method = input.PaymentMethod,
                PaidAt = _time.GetUtcNow().UtcDateTime,
                Amount = order.TotalAmount
            }, ct);

            await _uow.CommitAsync(ct);

            _logger.LogInformation("Order {OrderId} confirmed, paid {Amount} by {Method}",
                id, order.TotalAmount, input.PaymentMethod);
        }
        catch (Exception ex)
        {
            await _uow.RollbackAsync(CancellationToken.None);
            _logger.LogWarning("Confirmation of order {OrderId} was rolled back: {Reason}",
                id, ex.GetType().Name);
            throw;
        }
    }

    public async Task CancelOrderAsync(int id, CancellationToken ct = default)
    {
        await _uow.Orders.ChangeStatusAsync(id, OrderStatus.Cancelled, ct);
        _logger.LogInformation("Order {OrderId} cancelled", id);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        if (!await _uow.Orders.DeleteAsync(id, ct))
            throw new NotFoundException($"Order {id} not found");
        _logger.LogInformation("Order {OrderId} deleted", id);
    }
}
