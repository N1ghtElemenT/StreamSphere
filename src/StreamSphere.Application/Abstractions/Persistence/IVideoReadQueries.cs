using StreamSphere.Application.Common.Pagination;
using StreamSphere.Application.Features.Videos.Queries.GetVideoById;
using StreamSphere.Application.Features.Videos.Queries.SearchVideos;

namespace StreamSphere.Application.Abstractions.Persistence;

// Read-path порт: сложные чтения каталога (проекция в DTO, пагинация)
// отделяются от порта записи. Возвращает готовые Response-модели сценариев,
// а не сущности — контроллер/Handler не тянут лишние столбцы.
// Реализация (EF Core projection) — Infrastructure/Persistence/Queries.
public interface IVideoReadQueries
{
    Task<VideoDetailsResponse?> GetVideoDetailsAsync(Guid videoId, CancellationToken cancellationToken = default);

    Task<PagedResult<VideoListItem>> SearchAsync(
        string? searchTerm,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
