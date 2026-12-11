namespace StreamSphere.Api.Contracts.Playlists;

// HTTP-контракт добавления видео в плейлист: ID плейлиста в route,
// ID видео — в теле. Отдельный контракт из-за такого разделения параметров.
public sealed class AddVideoToPlaylistRequest
{
    public Guid VideoId { get; init; }
}
