namespace StreamSphere.Application.Features.Subscriptions.Commands.UnsubscribeFromChannel;

// Команда отписки. Симметрична подписке — отдельный сценарий, а не
// «те же данные с флагом», потому что у отписки свои правила.
public sealed record UnsubscribeFromChannelCommand(Guid ChannelId);
