using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Orders.Bll.Dto;
using Orders.Bll.Mapping;
using Orders.Bll.Services;
using Orders.Dal.Abstractions;
using Orders.Domain.Exceptions;
using Orders.Domain.Models;

namespace Orders.Tests;

public class OrderServiceTests
{
    private static readonly Guid Customer = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IPaymentRepository _payments = Substitute.For<IPaymentRepository>();
    private readonly OrderService _sut;

    public OrderServiceTests()
    {
        _uow.Orders.Returns(_orders);
        _uow.Products.Returns(_products);
        _uow.Payments.Returns(_payments);

        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<OrderProfile>(),
            NullLoggerFactory.Instance).CreateMapper();

        _sut = new OrderService(_uow, mapper, TimeProvider.System, NullLogger<OrderService>.Instance);
    }

    private static Order OrderWithItems(OrderStatus status) => new()
    {
        Id = 7,
        CustomerId = Customer,
        Status = status,
        TotalAmount = 100,
        Items = { new OrderItem { Id = 1, OrderId = 7, ProductId = 1, ProductName = "Кава", UnitPrice = 100, Quantity = 1 } }
    };

    // ---------- підтвердження ----------

    [Fact]
    public async Task Confirm_UnknownOrder_ThrowsNotFound_AndRollsBack()
    {
        _orders.GetWithItemsAsync(42, Arg.Any<CancellationToken>()).Returns((Order?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.ConfirmOrderAsync(42, new ConfirmOrderDto { PaymentMethod = "Card" }));

        await _uow.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_AlreadyConfirmedOrder_ThrowsConflict()
    {
        _orders.GetWithItemsAsync(7, Arg.Any<CancellationToken>()).Returns(OrderWithItems(OrderStatus.Confirmed));

        await Assert.ThrowsAsync<BusinessConflictException>(() =>
            _sut.ConfirmOrderAsync(7, new ConfirmOrderDto { PaymentMethod = "Card" }));

        await _payments.DidNotReceive().AddAsync(Arg.Any<OrderPayment>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_OrderWithoutItems_ThrowsConflict()
    {
        _orders.GetWithItemsAsync(7, Arg.Any<CancellationToken>())
            .Returns(new Order { Id = 7, CustomerId = Customer, Status = OrderStatus.Created });

        await Assert.ThrowsAsync<BusinessConflictException>(() =>
            _sut.ConfirmOrderAsync(7, new ConfirmOrderDto { PaymentMethod = "Card" }));
    }

    [Fact]
    public async Task Confirm_UnknownPaymentMethod_ThrowsValidation_BeforeTouchingDatabase()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.ConfirmOrderAsync(7, new ConfirmOrderDto { PaymentMethod = "Bitcoin" }));

        await _uow.DidNotReceive().BeginTransactionAsync(Arg.Any<System.Data.IsolationLevel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_CreatedOrder_MovesThroughBothStatuses_SavesPayment_AndCommits()
    {
        _orders.GetWithItemsAsync(7, Arg.Any<CancellationToken>()).Returns(OrderWithItems(OrderStatus.Created));

        await _sut.ConfirmOrderAsync(7, new ConfirmOrderDto { PaymentMethod = "Card" });

        Received.InOrder(() =>
        {
            _orders.ChangeStatusAsync(7, OrderStatus.AwaitingStock, Arg.Any<CancellationToken>());
            _orders.ChangeStatusAsync(7, OrderStatus.Confirmed, Arg.Any<CancellationToken>());
            _payments.AddAsync(Arg.Is<OrderPayment>(p => p!.OrderId == 7 && p.Amount == 100 && p.Method == "Card"),
                Arg.Any<CancellationToken>());
            _uow.CommitAsync(Arg.Any<CancellationToken>());
        });
        await _uow.DidNotReceive().RollbackAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_WhenPaymentFails_RollsBackTheStatusChange()
    {
        _orders.GetWithItemsAsync(7, Arg.Any<CancellationToken>()).Returns(OrderWithItems(OrderStatus.AwaitingStock));
        _payments.AddAsync(Arg.Any<OrderPayment>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new BusinessConflictException("Order 7 is already paid"));

        await Assert.ThrowsAsync<BusinessConflictException>(() =>
            _sut.ConfirmOrderAsync(7, new ConfirmOrderDto { PaymentMethod = "Card" }));

        await _orders.Received(1).ChangeStatusAsync(7, OrderStatus.Confirmed, Arg.Any<CancellationToken>());
        await _uow.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    // ---------- створення ----------

    [Fact]
    public async Task Create_UnknownProductInSecondLine_ThrowsValidation_AndRollsBackHeader()
    {
        _orders.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>()).Returns(10);
        _products.GetByIdAsync(1, Arg.Any<CancellationToken>())
            .Returns(new Product { Id = 1, Name = "Кава", Price = 50 });
        _products.GetByIdAsync(999, Arg.Any<CancellationToken>()).Returns((Product?)null);

        var input = new CreateOrderDto
        {
            CustomerId = Customer,
            Items =
            {
                new CreateOrderItemDto { ProductId = 1, Quantity = 2 },
                new CreateOrderItemDto { ProductId = 999, Quantity = 1 }
            }
        };

        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(input));

        await _orders.Received(1).AddItemAsync(Arg.Is<OrderItem>(i => i!.ProductId == 1), Arg.Any<CancellationToken>());
        await _uow.Received(1).RollbackAsync(Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_TakesNameAndPriceFromProductTable_AndStoresTotal()
    {
        _orders.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>()).Returns(10);
        _products.GetByIdAsync(1, Arg.Any<CancellationToken>())
            .Returns(new Product { Id = 1, Name = "Кава", Price = 50 });
        _orders.GetWithItemsAsync(10, Arg.Any<CancellationToken>()).Returns(OrderWithItems(OrderStatus.Created));

        await _sut.CreateAsync(new CreateOrderDto
        {
            CustomerId = Customer,
            Items = { new CreateOrderItemDto { ProductId = 1, Quantity = 3 } }
        });

        await _orders.Received(1).AddItemAsync(
            Arg.Is<OrderItem>(i => i!.ProductName == "Кава" && i.UnitPrice == 50 && i.Quantity == 3),
            Arg.Any<CancellationToken>());
        await _orders.Received(1).UpdateTotalAsync(10, 150, Arg.Any<CancellationToken>());
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_EmptyCustomer_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(new CreateOrderDto
        {
            CustomerId = Guid.Empty,
            Items = { new CreateOrderItemDto { ProductId = 1, Quantity = 1 } }
        }));
    }

    // ---------- читання ----------

    [Fact]
    public async Task GetById_UnknownOrder_ThrowsNotFound()
    {
        _orders.GetWithItemsAsync(5, Arg.Any<CancellationToken>()).Returns((Order?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(5));
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    public async Task GetByCustomer_InvalidPaging_ThrowsValidation(int skip, int take)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetByCustomerAsync(Customer, skip, take));
    }
}
