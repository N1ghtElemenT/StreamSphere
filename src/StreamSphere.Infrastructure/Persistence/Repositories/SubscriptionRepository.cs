using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Subscriptions;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта ISubscriptionRepository (EF Core).
// GetAsync возвращает отслеживаемую сущность: RemoveAsync помечает строку
// на удаление, фиксация — через IUnitOfWork в Handler'е (UnsubscribeFromChannel).
internal sealed class SubscriptionRepository(AppDbContext db) : ISubscriptionRepository
{
    public Task<Subscription?> GetAsync(
        Guid subscriberId,
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        db.Subscriptions.SingleOrDefaultAsync(
            s => s.SubscriberId == subscriberId && s.ChannelId == channelId,
            cancellationToken);

    public async Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default) =>
        await db.Subscriptions.AddAsync(subscription, cancellationToken);

    public Task RemoveAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        db.Subscriptions.Remove(subscription);
        return Task.CompletedTask;
    }
}
