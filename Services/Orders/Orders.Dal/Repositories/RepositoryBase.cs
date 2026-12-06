using System.Data;
using Microsoft.Data.SqlClient;

namespace Orders.Dal.Repositories;

/// <summary>
/// Спільна основа всіх репозиторіїв. Рядок підключення сюди не потрапляє: репозиторій
/// отримує готове з'єднання та доступ до поточної транзакції Unit of Work.
/// </summary>
public abstract class RepositoryBase
{
    protected readonly SqlConnection Connection;
    private readonly Func<SqlTransaction?> _currentTransaction;

    protected RepositoryBase(SqlConnection connection, Func<SqlTransaction?> currentTransaction)
    {
        Connection = connection;
        _currentTransaction = currentTransaction;
    }

    /// <summary>Поточна транзакція Unit of Work (null, якщо її не розпочато).</summary>
    protected SqlTransaction? Transaction => _currentTransaction();

    protected async Task EnsureOpenAsync(CancellationToken ct)
    {
        if (Connection.State != ConnectionState.Open)
            await Connection.OpenAsync(ct);
    }
}
