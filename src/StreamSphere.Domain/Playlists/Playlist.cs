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
    public const int TitleMaxLength = 100;
    public const int MaxItems = 500;

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    // Коллекция элементов принадлежит агрегату: мутировать её можно только
    // через методы Playlist. Backing field _items — привычный для EF Core
    // способ хранить навигацию (см. PlaylistConfiguration).
    private readonly List<PlaylistItem> _items = new();

    public IReadOnlyList<PlaylistItem> Items => _items;

    private Playlist()
    {
    }

    public static Playlist Create(Guid ownerId, string title, string? description)
    {
        if (ownerId == Guid.Empty)
        {
            throw new DomainRuleException("Playlist owner is required.");
        }

        // Id и CreatedAtUtc задаёт базовый Entity (Guid.CreateVersion7).
        return new Playlist
        {
            OwnerId = ownerId,
            Title = NormalizeTitle(title),
            Description = description?.Trim()
        };
    }

    public void Rename(string newTitle)
    {
        Title = NormalizeTitle(newTitle);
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

    // Новое упорядочивание: клиент присылает полный список ID в желаемом
    // порядке. Правила агрегата: состав плейлиста не меняется (те же видео,
    // без дубликатов и «чужих» ID) — меняется только позиция Order.
    // Нарушение -> DomainRuleException -> HTTP 409.
    public void Reorder(IReadOnlyList<Guid> orderedVideoIds)
    {
        if (orderedVideoIds is null)
        {
            throw new DomainRuleException("Reorder list is required.");
        }

        if (orderedVideoIds.Count != _items.Count)
        {
            throw new DomainRuleException(
                $"Reorder list must contain exactly the { _items.Count } video(s) of the playlist.");
        }

        if (orderedVideoIds.Distinct().Count() != orderedVideoIds.Count)
        {
            throw new DomainRuleException("Reorder list must not contain duplicates.");
        }

        // Пересобираем коллекцию в новом порядке: и позиции Order, и порядок
        // самого списка _items должны совпадать — иначе RemoveVideo после
        // Reorder пересчитал бы позиции не в том порядке.
        var reordered = new List<PlaylistItem>(_items.Count);

        foreach (var videoId in orderedVideoIds)
        {
            var item = _items.FirstOrDefault(i => i.VideoId == videoId);
            if (item is null)
            {
                throw new DomainRuleException("Reorder list contains a video that is not in the playlist.");
            }

            reordered.Add(item);
        }

        _items.Clear();
        _items.AddRange(reordered);

        for (var i = 0; i < _items.Count; i++)
        {
            _items[i].MoveTo(i + 1);
        }
    }

    public bool Contains(Guid videoId) => _items.Any(i => i.VideoId == videoId);

    public int Count => _items.Count;

    private static string NormalizeTitle(string? title)
    {
        var trimmed = title?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainRuleException("Playlist title is required.");
        }

        if (trimmed.Length > TitleMaxLength)
        {
            throw new DomainRuleException($"Playlist title must be {TitleMaxLength} characters or fewer.");
        }

        return trimmed;
    }
}
