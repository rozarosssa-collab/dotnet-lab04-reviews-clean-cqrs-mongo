using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Dal.Abstractions;
using Orders.Domain.Models;

namespace Orders.Dal.Repositories;

/// <summary>Репозиторій знімків товарів (таблиця ProductSnapshots).</summary>
public sealed class ProductRepository : BaseDapperRepository<Product>, IProductRepository
{
    public ProductRepository(SqlConnection connection, Func<SqlTransaction?> currentTransaction)
        : base(connection, currentTransaction, "dbo.ProductSnapshots") { }

    protected override string Columns => "Id, Name, Price, UpdatedAt";

    // Id надходить із каталогу, а не генерується тут, тому він входить до INSERT
    protected override string InsertSql => @"
        INSERT INTO dbo.ProductSnapshots (Id, Name, Price)
        OUTPUT INSERTED.Id
        VALUES (@Id, @Name, @Price)";

    protected override object InsertParameters(Product product) => new
    {
        product.Id,
        product.Name,
        product.Price
    };

    public async Task<bool> UpdateAsync(Product product, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE dbo.ProductSnapshots
            SET Name = @Name, Price = @Price, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id";

        await EnsureOpenAsync(ct);
        var affected = await Connection.ExecuteAsync(new CommandDefinition(sql,
            new { product.Id, product.Name, product.Price }, Transaction, cancellationToken: ct));
        return affected > 0;
    }
}
