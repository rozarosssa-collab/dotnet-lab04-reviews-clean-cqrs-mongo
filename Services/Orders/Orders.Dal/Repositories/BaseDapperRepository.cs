using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Dal.Abstractions;
using Orders.Domain.Exceptions;

namespace Orders.Dal.Repositories;

/// <summary>
/// CRUD, який однаковий для всіх таблиць із ключем Id, написано один раз. Конкретний
/// репозиторій задає лише назву таблиці, список стовпців та INSERT.
/// Назва таблиці й стовпці — константи з коду, а не вхідні дані, тому їх підстановка
/// в текст запиту безпечна; усі значення передаються тільки параметрами.
/// </summary>
public abstract class BaseDapperRepository<T> : RepositoryBase, IGenericRepository<T>
    where T : class
{
    private readonly string _table;

    protected BaseDapperRepository(SqlConnection connection,
        Func<SqlTransaction?> currentTransaction, string table)
        : base(connection, currentTransaction)
    {
        _table = table;
    }

    /// <summary>Стовпці для SELECT: "Id, Name, ...".</summary>
    protected abstract string Columns { get; }

    /// <summary>INSERT, що повертає ключ нового запису через OUTPUT INSERTED.Id.</summary>
    protected abstract string InsertSql { get; }

    protected abstract object InsertParameters(T entity);

    /// <summary>Умова для таблиць із м'яким видаленням, напр. "IsDeleted = 0"; null — без умови.</summary>
    protected virtual string? ActiveCondition => null;

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        var active = ActiveCondition is null ? "" : $" AND {ActiveCondition}";
        var sql = $"SELECT {Columns} FROM {_table} WHERE Id = @Id{active}";
        return await Connection.QuerySingleOrDefaultAsync<T>(
            new CommandDefinition(sql, new { Id = id }, Transaction, cancellationToken: ct));
    }

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        var where = ActiveCondition is null ? "" : $" WHERE {ActiveCondition}";
        var sql = $"SELECT {Columns} FROM {_table}{where} ORDER BY Id";
        var rows = await Connection.QueryAsync<T>(
            new CommandDefinition(sql, transaction: Transaction, cancellationToken: ct));
        return rows.AsList();
    }

    public virtual async Task<int> AddAsync(T entity, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        try
        {
            return await Connection.ExecuteScalarAsync<int>(
                new CommandDefinition(InsertSql, InsertParameters(entity), Transaction,
                    cancellationToken: ct));
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)   // порушення UNIQUE / PRIMARY KEY
        {
            throw new BusinessConflictException("Record with the same key already exists");
        }
    }

    public virtual async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        await EnsureOpenAsync(ct);
        var affected = await Connection.ExecuteAsync(
            new CommandDefinition($"DELETE FROM {_table} WHERE Id = @Id", new { Id = id },
                Transaction, cancellationToken: ct));
        return affected > 0;
    }
}
