using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;

namespace StreamSphere.Application.Features.Videos.Queries.SearchVideos;

// Хендлер поиска видео: чтение через read-порт IVideoReadQueries,
// который сразу возвращает PagedResult<VideoListItem> (проекция и пагинация
// выполняются в Infrastructure). Пустой список — не 404, а 200 с пустыми Items
// (empty state на фронте).
public sealed class SearchVideosHandler
{
    private readonly IVideoReadQueries _videoReadQueries;

    public SearchVideosHandler(IVideoReadQueries videoReadQueries)
    {
        _videoReadQueries = videoReadQueries;
    }

    public Task<PagedResult<VideoListItem>> Handle(SearchVideosQuery query, CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - return await _videoReadQueries.SearchAsync(
        //          query.SearchTerm, query.Page, query.PageSize, ct);
        throw new NotImplementedException("Сценарий SearchVideos будет реализован при разработке.");
    }
}
