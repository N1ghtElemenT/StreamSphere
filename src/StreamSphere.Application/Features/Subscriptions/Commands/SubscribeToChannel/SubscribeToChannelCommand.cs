namespace StreamSphere.Application.Features.Subscriptions.Commands.SubscribeToChannel;

// Команда подписки на канал. Канал — из route, подписчик — из ICurrentUser.
public sealed record SubscribeToChannelCommand(Guid ChannelId);
