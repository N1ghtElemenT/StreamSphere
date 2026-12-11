using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Playlists;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта IPlaylistRepository (EF Core). МАКЕТ: заглушки методов.
internal sealed class PlaylistRepository : IPlaylistRepository
{
    public Task<Playlist?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task<IReadOnlyList<Playlist>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task AddAsync(Playlist playlist, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
