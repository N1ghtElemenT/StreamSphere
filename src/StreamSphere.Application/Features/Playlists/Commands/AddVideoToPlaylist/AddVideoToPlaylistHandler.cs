using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Playlists.Commands.AddVideoToPlaylist;

// Handler добавления видео в плейлист: сначала права владельца (BOLA),
// затем доменные правила плейлиста (дубликаты, лимит). Тело — макет.
public sealed class AddVideoToPlaylistHandler
{
    private readonly IPlaylistRepository _playlists;
    private readonly IVideoRepository _videos;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public AddVideoToPlaylistHandler(
        IPlaylistRepository playlists,
        IVideoRepository videos,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _playlists = playlists;
        _videos = videos;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public Task<Result> Handle(AddVideoToPlaylistCommand command, CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - playlist = await _playlists.GetByIdAsync(command.PlaylistId) — иначе 404;
        //    - userId = _currentUser.UserId; playlist.OwnerId != userId -> Result.Forbidden() (BOLA);
        //    - video = await _videos.GetByIdAsync(command.VideoId) — иначе 404;
        //    - доменное правило добавления (дубликаты/лимит);
        //    - _unitOfWork.SaveChangesAsync.
        throw new NotImplementedException("Сценарий AddVideoToPlaylist будет реализован при разработке.");
    }
}
