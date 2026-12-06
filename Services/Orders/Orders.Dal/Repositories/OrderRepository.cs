using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Dal.Abstractions;
using Orders.Domain.Exceptions;
using Orders.Domain.Models;

namespace Orders.Dal.Repositories;

public sealed class OrderRepository : BaseDapperRepository<Order>, IOrderRepository
{
    public OrderRepository(SqlConnection connection, Func<SqlTransaction?> currentTransaction)
        : base(connection, currentTransaction, "dbo.Orders") { }

    protected override string Columns => "Id, CustomerId, Status, TotalAmount, CreatedAt, UpdatedAt";

    protected override string? ActiveCondition => "IsDeleted = 0";

    protected override string InsertSql => @"
        INSERT INTO dbo.Orders (CustomerId, Status, TotalAmount)
        OUTPUT INSERTED.Id
        VALUES (@CustomerId, @Status, @TotalAmount)";

    protected override object InsertParameters(Order order) => new
    {
        order.CustomerId,
        Status = (int)order.Status,
        order.TotalAmount
    };

    public async Task<Order?> GetWithItemsAsync(int orderId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT o.Id, o.CustomerId, o.Status, o.TotalAmount, o.CreatedAt, o.UpdatedAt,
                   i.Id, i.OrderId, i.ProductId, i.ProductName, i.Quantity, i.UnitPrice
            FROM dbo.Orders o
            LEFT JOIN dbo.OrderItems i ON i.OrderId = o.Id
            WHERE o.Id = @OrderId AND o.IsDeleted = 0
            ORDER BY i.Id";

        await EnsureOpenAsync(ct);

        Order? result = null;
        await Connection.QueryAsync<Order, OrderItem?, Order>(
            new CommandDefinition(sql, new { OrderId = orderId }, Transaction, cancellationToken: ct),
            (order, item) =>
            {
                // кожен рядок JOIN містить те саме замовлення й одну позицію (або NULL)
                result ??= order;
                if (item is not null) result.Items.Add(item);
                return result;
            },
            splitOn: "Id");   // другий стовпець Id — початок OrderItem

        return result;
    }

    public async Task<IReadOnlyList<Order>> GetByCustomerAsync(Guid customerId, int skip, int take,
        CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        var rows = await Connection.QueryAsync<Order>(new CommandDefinition(
            "dbo.usp_GetOrdersByCustomer",
            new { CustomerId = customerId, Skip = skip, Take = take },
            Transaction,
            commandType: CommandType.StoredProcedure,
            cancellationToken: ct));
        return rows.AsList();
    }

    public async Task AddItemAsync(OrderItem item, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, Quantity, UnitPrice)
            VALUES (@OrderId, @ProductId, @ProductName, @Quantity, @UnitPrice)";

        await EnsureOpenAsync(ct);
        await Connection.ExecuteAsync(new CommandDefinition(sql,
            new { item.OrderId, item.ProductId, item.ProductName, item.Quantity, item.UnitPrice },
            Transaction, cancellationToken: ct));
    }

    public async Task UpdateTotalAsync(int orderId, decimal totalAmount, CancellationToken ct = default)
    {
        const string sql = "UPDATE dbo.Orders SET TotalAmount = @TotalAmount WHERE Id = @OrderId";

        await EnsureOpenAsync(ct);
        await Connection.ExecuteAsync(new CommandDefinition(sql,
            new { OrderId = orderId, TotalAmount = totalAmount }, Transaction, cancellationToken: ct));
    }

    public async Task ChangeStatusAsync(int orderId, OrderStatus newStatus, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        try
        {
            await Connection.ExecuteAsync(new CommandDefinition(
                "dbo.usp_ChangeOrderStatus",
                new { OrderId = orderId, NewStatus = (int)newStatus },
                Transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: ct));
        }
        catch (SqlException ex) when (ex.Number == 50002)
        {
            throw new NotFoundException($"Order {orderId} not found");
        }
        catch (SqlException ex) when (ex.Number == 50003)
        {
            throw new BusinessConflictException(
                $"Order {orderId}: transition to {newStatus} is not allowed from the current status");
        }
    }

    /// <summary>Замовлення не видаляються фізично — лише позначаються IsDeleted.</summary>
    public override async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        var affected = await Connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "dbo.usp_SoftDeleteOrder", new { OrderId = id }, Transaction,
            commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return affected > 0;
    }
}
