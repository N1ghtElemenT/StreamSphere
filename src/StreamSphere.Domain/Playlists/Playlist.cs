using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;
using StreamSphere.Domain.Videos.Events;

namespace StreamSphere.Domain.Playlists;

// Плейлист — упорядоченный список видео пользователя.
// Ключевое доменное правило этого агрегата: один и тот же видеофрагмент
// нельзя добавить в плейлист дважды (правило продукта), а также есть лимит
// элементов. Оба правила проверяются здесь — в AddVideo, — потому что они
// относятся к целостности одного агрегата, а не к внешним данным.
//
// Обратите внимание: Handler (Application) вызывает playlist.AddVideo(...)
// и НЕ пишет сам if (дубликат) — иначе правило разъехалось бы по двум слоям.
public sealed class Playlist : Entity
{
    public const int NameMaxLength = 100;
    public const int MaxItems = 500;

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    // Коллекция элементов принадлежит агрегату: мутировать её можно только
    // через методы Playlist. Backing field _items — привычный для EF Core
    // способ хранить навигацию (см. PlaylistConfiguration).
    private readonly List<PlaylistItem> _items = new();

    public IReadOnlyList<PlaylistItem> Items => _items;

    private Playlist()
    {
    }

    public static Playlist Create(Guid ownerId, string name, string? description)
    {
        if (ownerId == Guid.Empty)
        {
            throw new DomainRuleException("Playlist owner is required.");
        }

        return new Playlist
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = NormalizeName(name),
            Description = description?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Rename(string newName)
    {
        Name = NormalizeName(newName);
    }

    // Добавление видео: здесь живут оба правила продукта —
    //   1) дубликат запрещён (если иное не оговорено правилами продукта);
    //   2) размер плейлиста ограничен.
    // Нарушение -> DomainRuleException -> GlobalExceptionHandler -> HTTP 409.
    public void AddVideo(Guid videoId)
    {
        if (videoId == Guid.Empty)
        {
            throw new DomainRuleException("Video is required.");
        }

        if (_items.Any(i => i.VideoId == videoId))
        {
            throw new DomainRuleException("This video is already in the playlist.");
        }

        if (_items.Count >= MaxItems)
        {
            throw new DomainRuleException($"Playlist cannot contain more than {MaxItems} videos.");
        }

        _items.Add(PlaylistItem.Create(Id, videoId, _items.Count + 1));
    }

    // Удаление: пересчитываем позиции, чтобы порядок оставался плотным (1..n).
    // Правило «видео должно быть в плейлисте» — отсутствие элемента не ошибка
    // с точки зрения агрегата, поэтому метод просто ничего не делает.
    public void RemoveVideo(Guid videoId)
    {
        var index = _items.FindIndex(i => i.VideoId == videoId);
        if (index < 0)
        {
            return;
        }

        _items.RemoveAt(index);

        for (var i = index; i < _items.Count; i++)
        {
            _items[i].MoveTo(i + 1);
        }
    }

    public bool Contains(Guid videoId) => _items.Any(i => i.VideoId == videoId);

    public int Count => _items.Count;

    private static string NormalizeName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainRuleException("Playlist name is required.");
        }

        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainRuleException($"Playlist name must be {NameMaxLength} characters or fewer.");
        }

        return trimmed;
    }
}
