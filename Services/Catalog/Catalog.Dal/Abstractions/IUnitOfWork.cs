namespace Catalog.Dal.Abstractions;

/// <summary>
/// Об'єднує репозиторії та єдиний SaveChangesAsync: усі зміни бізнес-операції потрапляють
/// у базу однією транзакцією, коли сервіс викликає його наприкінці.
/// </summary>
public interface IUnitOfWork
{
    IProductRepository Products { get; }
    ICategoryRepository Categories { get; }
    ITagRepository Tags { get; }
    IProductTagRepository ProductTags { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
