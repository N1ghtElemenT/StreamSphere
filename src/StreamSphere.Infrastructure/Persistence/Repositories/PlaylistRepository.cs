using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Playlists;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта IPlaylistRepository (EF Core).
//
// GetByIdAsync подгружает Items (Include): агрегат Playlist изменяется
// только целиком — AddVideo/RemoveVideo/Reorder оперируют над коллекцией,
// поэтому без элементов change tracking не увидит изменения позиций.
// Сортировка внутри Include задаёт порядок чтения по Order.
internal sealed class PlaylistRepository(AppDbContext db) : IPlaylistRepository
{
    public Task<Playlist?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Playlists
            .Include(p => p.Items.OrderBy(i => i.Order))
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Playlist>> GetByOwnerIdAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default) =>
        await db.Playlists
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Playlist playlist, CancellationToken cancellationToken = default) =>
        await db.Playlists.AddAsync(playlist, cancellationToken);
}
