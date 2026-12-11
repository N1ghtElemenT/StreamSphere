namespace StreamSphere.Application.Features.Playlists.Queries.GetPlaylistById;

// Ответ плейлиста: метаданные + краткие карточки входящих видео.
public sealed record PlaylistDetailsResponse(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyList<PlaylistVideoItem> Videos);

// Лёгкая карточка видео внутри плейлиста — без полей страницы просмотра.
public sealed record PlaylistVideoItem(
    Guid Id,
    string Title,
    TimeSpan Duration);
