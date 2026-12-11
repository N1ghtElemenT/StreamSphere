namespace StreamSphere.Application.Features.Playlists.Commands.CreatePlaylist;

// Валидатор создания плейлиста: имя обязательно и не длиннее лимита.
public sealed class CreatePlaylistValidator
{
    public IReadOnlyList<string> Validate(CreatePlaylistCommand command)
    {
        // Макет: правила добавляются при реализации.
        return Array.Empty<string>();
    }
}
