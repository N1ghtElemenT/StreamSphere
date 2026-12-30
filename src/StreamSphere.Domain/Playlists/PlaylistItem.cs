using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;

namespace StreamSphere.Domain.Playlists;

// Элемент плейлиста: отдельная сущность внутри агрегата Playlist.
// Выделена не случайно: у элемента есть своё состояние (позиция, дата добавления),
// но снаружи он доступен только через Playlist — внешний код не может
// «подложить» видео в плейлист, минуя правила Playlist.AddVideo.
public sealed class PlaylistItem : Entity
{
    public Guid PlaylistId { get; private set; }

    public Guid VideoId { get; private set; }

    // Порядок внутри плейлиста: 1-based позиция, назначается при добавлении
    // и при Reorder. Название Order подчёркивает суть («порядок»), а не
    // «абстрактную позицию»: именно порядок пользователь и меняет.
    public int Order { get; private set; }

    private PlaylistItem()
    {
    }

    internal static PlaylistItem Create(Guid playlistId, Guid videoId, int order)
    {
        // Id и CreatedAtUtc задаёт базовый Entity (Guid.CreateVersion7).
        return new PlaylistItem
        {
            PlaylistId = playlistId,
            VideoId = videoId,
            Order = order
        };
    }

    internal void MoveTo(int newOrder)
    {
        if (newOrder < 1)
        {
            throw new DomainRuleException("Playlist order must be positive.");
        }

        Order = newOrder;
    }
}
