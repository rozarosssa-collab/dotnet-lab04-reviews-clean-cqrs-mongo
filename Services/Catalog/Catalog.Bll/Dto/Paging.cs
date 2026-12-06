namespace Catalog.Bll.Dto;

/// <summary>
/// Параметри запиту колекції товарів. sortBy: name, price або created; sortDir: asc або desc.
/// Фільтрація, сортування й сторінка виконуються в SQL, до ToListAsync.
/// </summary>
public record ProductQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    int? CategoryId = null,
    string SortBy = "name",
    string SortDir = "asc");

/// <summary>Відповідь із пагінацією: items плюс метадані; totalCount рахує БД, а не поточна сторінка.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;
}
