using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Channels.Queries.GetChannelById;

// Хендлер карточки канала: чтение через порт + проекция в DTO.
public sealed class GetChannelByIdHandler
{
    private readonly IChannelRepository _channels;

    public GetChannelByIdHandler(IChannelRepository channels)
    {
        _channels = channels;
    }

    public Task<Result<ChannelDetailsResponse>> Handle(GetChannelByIdQuery query, CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - channel = await _channels.GetByIdAsync(query.ChannelId);
        //    - if (channel is null) return Result<ChannelDetailsResponse>.NotFound();
        //    - проекция в ChannelDetailsResponse.
        throw new NotImplementedException("Сценарий GetChannelById будет реализован при разработке.");
    }
}
