using System.Data;
using Microsoft.Data.SqlClient;
using Orders.Dal.Abstractions;
using Orders.Domain.Exceptions;
using Orders.Domain.Models;

namespace Orders.Dal.Repositories;

/// <summary>
/// Репозиторій на чистому ADO.NET: без Dapper і без IGenericRepository. Показує роботу
/// з командою, параметрами, читачем і транзакцією Unit of Work «вручну».
/// </summary>
public sealed class PaymentRepository : RepositoryBase, IPaymentRepository
{
    public PaymentRepository(SqlConnection connection, Func<SqlTransaction?> currentTransaction)
        : base(connection, currentTransaction) { }

    public async Task<OrderPayment?> GetByOrderIdAsync(int orderId, CancellationToken ct = default)
    {
        const string sql =
            "SELECT OrderId, Method, PaidAt, Amount FROM dbo.OrderPayments WHERE OrderId = @OrderId";

        await EnsureOpenAsync(ct);
        await using var command = new SqlCommand(sql, Connection, Transaction);
        command.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;

        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;

        return new OrderPayment
        {
            OrderId = reader.GetInt32(0),
            Method = reader.GetString(1),
            PaidAt = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
            Amount = reader.GetDecimal(3)
        };
    }

    public async Task AddAsync(OrderPayment payment, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO dbo.OrderPayments (OrderId, Method, PaidAt, Amount)
            VALUES (@OrderId, @Method, @PaidAt, @Amount)";

        await EnsureOpenAsync(ct);
        await using var command = new SqlCommand(sql, Connection, Transaction);
        command.Parameters.Add("@OrderId", SqlDbType.Int).Value = payment.OrderId;
        command.Parameters.Add("@Method", SqlDbType.NVarChar, 32).Value = payment.Method;
        command.Parameters.Add("@PaidAt", SqlDbType.DateTime2).Value =
            (object?)payment.PaidAt ?? DBNull.Value;
        var amount = command.Parameters.Add("@Amount", SqlDbType.Decimal);
        amount.Precision = 18;
        amount.Scale = 2;
        amount.Value = payment.Amount;

        try
        {
            await command.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)   // PK = OrderId: оплата вже є
        {
            throw new BusinessConflictException($"Order {payment.OrderId} is already paid");
        }
        catch (SqlException ex) when (ex.Number == 547)            // FK: замовлення не існує
        {
            throw new NotFoundException($"Order {payment.OrderId} not found");
        }
    }
}
