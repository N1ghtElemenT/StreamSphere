namespace StreamSphere.Application.Features.Playlists.Commands.CreatePlaylist;

// Результат создания плейлиста.
public sealed record PlaylistCreatedResult(Guid PlaylistId, string Name);
