namespace Reviews.Application.Common.Interfaces;

/// <summary>Початкові дані однієї колекції; повторний запуск не створює дублів.</summary>
public interface IDataSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}
