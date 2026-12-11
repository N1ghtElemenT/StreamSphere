namespace StreamSphere.Application.Features.Videos.Queries.SearchVideos;

// Элемент списка каталога: только поля карточки видео.
// Отдельный тип вместо VideoDetailsResponse, потому что экран списка
// требует меньше данных — контракты чтения не унифицируются принудительно.
public sealed record VideoListItem(
    Guid Id,
    string Title,
    string ChannelName,
    TimeSpan Duration,
    long ViewCount,
    DateTime CreatedAtUtc);
