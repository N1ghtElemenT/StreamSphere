using Microsoft.AspNetCore.Mvc;
using StreamSphere.Api.Contracts.Playlists;
using StreamSphere.Api.Extensions;
using StreamSphere.Application.Features.Playlists.Commands.AddVideoToPlaylist;
using StreamSphere.Application.Features.Playlists.Commands.CreatePlaylist;
using StreamSphere.Application.Features.Playlists.Queries.GetPlaylistById;

namespace StreamSphere.Api.Controllers;

// Тонкий контроллер плейлистов: HTTP -> Command/Query -> Handler -> HTTP.
[ApiController]
[Route("api/playlists")]
public sealed class PlaylistsController : ControllerBase
{
    private readonly CreatePlaylistHandler _createPlaylist;
    private readonly GetPlaylistByIdHandler _getPlaylistById;
    private readonly AddVideoToPlaylistHandler _addVideoToPlaylist;

    public PlaylistsController(
        CreatePlaylistHandler createPlaylist,
        GetPlaylistByIdHandler getPlaylistById,
        AddVideoToPlaylistHandler addVideoToPlaylist)
    {
        _createPlaylist = createPlaylist;
        _getPlaylistById = getPlaylistById;
        _addVideoToPlaylist = addVideoToPlaylist;
    }

    // GET /api/playlists/{id} — карточка плейлиста.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlaylistDetailsResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _getPlaylistById.Handle(new GetPlaylistByIdQuery(id), cancellationToken);
        return result.ToHttpResult(this);
    }

    // POST /api/playlists — создание плейлиста (владелец — из токена).
    [HttpPost]
    public async Task<ActionResult<PlaylistCreatedResult>> Create(
        [FromBody] CreatePlaylistCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _createPlaylist.Handle(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.PlaylistId }, result);
    }

    // POST /api/playlists/{id}/videos — добавление видео в плейлист.
    // Проверка владельца (BOLA) — внутри Handler'а, а не в контроллере.
    [HttpPost("{id:guid}/videos")]
    public async Task<IActionResult> AddVideo(
        Guid id,
        [FromBody] AddVideoToPlaylistRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _addVideoToPlaylist.Handle(
            new AddVideoToPlaylistCommand(id, request.VideoId),
            cancellationToken);

        return result.ToHttpResult(this);
    }
}
