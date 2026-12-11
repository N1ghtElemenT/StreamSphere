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

    // Порядок внутри плейлиста: 1-based позиция, назначается при добавлении.
    public int Position { get; private set; }

    private PlaylistItem()
    {
    }

    internal static PlaylistItem Create(Guid playlistId, Guid videoId, int position)
    {
        return new PlaylistItem
        {
            Id = Guid.NewGuid(),
            PlaylistId = playlistId,
            VideoId = videoId,
            Position = position,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    internal void MoveTo(int newPosition)
    {
        if (newPosition < 1)
        {
            throw new DomainRuleException("Playlist position must be positive.");
        }

        Position = newPosition;
    }
}
