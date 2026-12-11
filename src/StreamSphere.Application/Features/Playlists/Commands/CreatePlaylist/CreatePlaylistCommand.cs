namespace StreamSphere.Application.Features.Playlists.Commands.CreatePlaylist;

// Команда создания плейлиста. Владелец — из ICurrentUser, не из тела запроса.
public sealed record CreatePlaylistCommand(
    string Name,
    string? Description);
