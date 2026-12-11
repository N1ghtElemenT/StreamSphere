using StreamSphere.Domain.Subscriptions;

namespace StreamSphere.Application.Abstractions.Persistence;

// Порт репозитория подписок. Есть проверка существования подписки —
// сценарий «подписан ли пользователь» не должен дублироваться в нескольких местах.
public interface ISubscriptionRepository
{
    Task<Subscription?> GetAsync(
        Guid subscriberId,
        Guid channelId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default);

    Task RemoveAsync(Subscription subscription, CancellationToken cancellationToken = default);
}
