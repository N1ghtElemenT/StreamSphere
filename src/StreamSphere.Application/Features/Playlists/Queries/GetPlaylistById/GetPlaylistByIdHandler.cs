using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Playlists.Queries.GetPlaylistById;

// Хендлер плейлиста: чтение через порт + проекция в PlaylistDetailsResponse.
public sealed class GetPlaylistByIdHandler
{
    private readonly IPlaylistRepository _playlists;

    public GetPlaylistByIdHandler(IPlaylistRepository playlists)
    {
        _playlists = playlists;
    }

    public Task<Result<PlaylistDetailsResponse>> Handle(
        GetPlaylistByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - playlist = await _playlists.GetByIdAsync(query.PlaylistId);
        //    - if (playlist is null) return Result<PlaylistDetailsResponse>.NotFound();
        //    - проверка видимости плейлиста (приватный — только владелец);
        //    - проекция в PlaylistDetailsResponse.
        throw new NotImplementedException("Сценарий GetPlaylistById будет реализован при разработке.");
    }
}
