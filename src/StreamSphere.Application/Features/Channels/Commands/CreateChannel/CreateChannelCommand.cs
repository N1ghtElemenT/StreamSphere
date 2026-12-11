namespace StreamSphere.Application.Features.Channels.Commands.CreateChannel;

// Команда создания канала. Владелец не передаётся извне —
// Handler берёт его из ICurrentUser: клиенту нельзя доверять OwnerId.
public sealed record CreateChannelCommand(
    string Name,
    string? Description);
