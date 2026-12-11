namespace StreamSphere.Application.Features.Channels.Commands.CreateChannel;

// Результат создания канала: ID и имя.
public sealed record ChannelCreatedResult(Guid ChannelId, string Name);
