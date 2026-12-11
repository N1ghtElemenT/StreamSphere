namespace StreamSphere.Application.Features.Subscriptions.Queries.GetSubscriptionStatus;

// Query статуса подписки текущего пользователя на канал —
// читается часто (кнопка на странице канала), поэтому отдельный лёгкий запрос.
public sealed record GetSubscriptionStatusQuery(Guid ChannelId);
