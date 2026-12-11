namespace StreamSphere.Application.Features.Videos.Queries.SearchVideos;

// Поиск видео с пагинацией. Поля отражают фильтры каталога;
// page/pageSize приходят из query string HTTP, но команда об этом не знает.
public sealed record SearchVideosQuery(
    string? SearchTerm,
    int Page = 1,
    int PageSize = 20);
