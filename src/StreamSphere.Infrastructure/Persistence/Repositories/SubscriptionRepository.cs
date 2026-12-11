using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Subscriptions;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта ISubscriptionRepository (EF Core). МАКЕТ: заглушки методов.
internal sealed class SubscriptionRepository : ISubscriptionRepository
{
    public Task<Subscription?> GetAsync(
        Guid subscriberId,
        Guid channelId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task RemoveAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
