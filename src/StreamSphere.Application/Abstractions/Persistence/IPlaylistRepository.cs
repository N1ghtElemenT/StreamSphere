using StreamSphere.Domain.Playlists;

namespace StreamSphere.Application.Abstractions.Persistence;

// Порт репозитория плейлистов: владелец читает свои плейлисты,
// сценарии добавления видео — через AddAsync. Реализация в Infrastructure.
public interface IPlaylistRepository
{
    Task<Playlist?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Playlist>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default);

    Task AddAsync(Playlist playlist, CancellationToken cancellationToken = default);
}
