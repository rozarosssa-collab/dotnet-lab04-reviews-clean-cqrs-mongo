using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Orders.Dal.Initialization;

/// <summary>
/// Готує порожню базу в контейнері: виконує schema.sql, procedures.sql і seed.sql з db/p1
/// (вони вбудовані в збірку). Якщо таблиця Orders уже існує, нічого не робить — тому
/// schema.sql, який починається з DROP TABLE, ніколи не стирає наявні дані.
/// </summary>
public static class DatabaseInitializer
{
    private static readonly string[] Scripts =
    {
        "db.p1.schema.sql",
        "db.p1.procedures.sql",
        "db.p1.seed.sql"
    };

    // у скриптах команда GO стоїть окремим рядком; SqlClient її не розуміє
    private static readonly Regex BatchSeparator =
        new(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <returns>true — скрипти виконано; false — схема вже була.</returns>
    public static async Task<bool> EnsureCreatedAsync(string connectionString, CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await OpenWithRetryAsync(connection, ct);

        await using (var check = new SqlCommand("SELECT OBJECT_ID(N'dbo.Orders', N'U')", connection))
        {
            if (await check.ExecuteScalarAsync(ct) is not DBNull and not null)
                return false;
        }

        foreach (var name in Scripts)
        {
            foreach (var batch in BatchSeparator.Split(await ReadScriptAsync(name)))
            {
                if (string.IsNullOrWhiteSpace(batch)) continue;
                await using var command = new SqlCommand(batch, connection);
                await command.ExecuteNonQueryAsync(ct);
            }
        }

        return true;
    }

    private static async Task<string> ReadScriptAsync(string resourceName)
    {
        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded script '{resourceName}' not found");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    // Контейнер SQL Server приймає з'єднання не відразу після старту
    private static async Task OpenWithRetryAsync(SqlConnection connection, CancellationToken ct)
    {
        const int attempts = 10;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await connection.OpenAsync(ct);
                return;
            }
            catch (SqlException) when (attempt < attempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }
}
