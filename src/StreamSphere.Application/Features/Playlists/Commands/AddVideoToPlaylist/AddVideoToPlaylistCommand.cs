namespace StreamSphere.Application.Features.Playlists.Commands.AddVideoToPlaylist;

// Команда добавления видео в плейлист. Оба ID приходят из route/body,
// но доступ к плейлисту проверяется по владельцу из ICurrentUser (защита BOLA).
public sealed record AddVideoToPlaylistCommand(
    Guid PlaylistId,
    Guid VideoId);
