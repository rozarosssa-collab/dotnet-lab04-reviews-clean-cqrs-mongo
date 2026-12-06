using System.Data;

namespace Orders.Dal.Abstractions;

/// <summary>
/// Одне з'єднання й одна транзакція на всі репозиторії бізнес-операції.
/// Екземпляр створюється на HTTP-запит (Scoped) і звільняється разом з ним.
/// </summary>
public interface IUnitOfWork : IAsyncDisposable
{
    IOrderRepository Orders { get; }
    IProductRepository Products { get; }
    IPaymentRepository Payments { get; }

    Task BeginTransactionAsync(IsolationLevel level = IsolationLevel.ReadCommitted,
        CancellationToken ct = default);

    Task CommitAsync(CancellationToken ct = default);

    /// <summary>Безпечно викликати, навіть якщо транзакції немає.</summary>
    Task RollbackAsync(CancellationToken ct = default);
}
