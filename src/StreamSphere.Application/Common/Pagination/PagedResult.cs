namespace StreamSphere.Application.Common.Pagination;

// Универсальная модель пагинации для списочных запросов (лента, поиск, комментарии).
// Общая для всех Features, поэтому в Common. Ограничивает pageSize сверху —
// защита от выгрузки миллионов строк одним запросом.
public sealed class PagedResult<T>
{
    public const int MaxPageSize = 100;

    public PagedResult(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        Page = Math.Max(1, page);
        PageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        Items = items;
        TotalCount = totalCount;
    }

    public IReadOnlyList<T> Items { get; }

    public int Page { get; }

    public int PageSize { get; }

    public int TotalCount { get; }

    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
