namespace StreamSphere.Application.Common.Pagination;

// Универсальный запрос страницы: нормализует page/pageSize ДО обращения к БД.
// Ограничение SafePageSize = 50 — защита от выгрузки миллионов строк одним
// запросом (ограничение применяется в конструкторе, поэтому «сырое» значение
// из HTTP-запроса не доходит ни до репозитория, ни до SQL).
// Общий для всех Features, поэтому в Common/Pagination.
public sealed class PagedRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;

    // Жёсткий потолок размера страницы для любых списочных запросов.
    public const int SafePageSize = 50;

    public PagedRequest(int page = DefaultPage, int pageSize = DefaultPageSize)
    {
        Page = page < DefaultPage ? DefaultPage : page;
        PageSize = Math.Clamp(pageSize, 1, SafePageSize);
    }

    public int Page { get; }

    public int PageSize { get; }

    // Смещение для Skip(...) — считается из уже нормализованных значений,
    // поэтому отрицательного Skip в SQL не бывает.
    public int Offset => (Page - 1) * PageSize;
}
