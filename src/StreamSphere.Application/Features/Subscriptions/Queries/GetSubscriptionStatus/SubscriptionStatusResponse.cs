namespace StreamSphere.Application.Features.Subscriptions.Queries.GetSubscriptionStatus;

// Ответ статуса подписки: булево значение + актуальный счётчик канала,
// чтобы фронт обновил кнопку и счётчик одним ответом.
public sealed record SubscriptionStatusResponse(
    bool IsSubscribed,
    long SubscriberCount);
