using Microsoft.AspNetCore.Mvc;
using StreamSphere.Api.Extensions;
using StreamSphere.Application.Features.Channels.Commands.CreateChannel;
using StreamSphere.Application.Features.Channels.Queries.GetChannelById;

namespace StreamSphere.Api.Controllers;

// Тонкий контроллер каналов: HTTP -> Command/Query -> Handler -> HTTP.
[ApiController]
[Route("api/channels")]
public sealed class ChannelsController : ControllerBase
{
    private readonly CreateChannelHandler _createChannel;
    private readonly GetChannelByIdHandler _getChannelById;

    public ChannelsController(
        CreateChannelHandler createChannel,
        GetChannelByIdHandler getChannelById)
    {
        _createChannel = createChannel;
        _getChannelById = getChannelById;
    }

    // GET /api/channels/{id} — карточка канала.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ChannelDetailsResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _getChannelById.Handle(new GetChannelByIdQuery(id), cancellationToken);
        return result.ToHttpResult(this);
    }

    // POST /api/channels — создание канала (владелец берётся из токена на сервере).
    [HttpPost]
    public async Task<ActionResult<ChannelCreatedResult>> Create(
        [FromBody] CreateChannelCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _createChannel.Handle(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.ChannelId }, result);
    }
}
