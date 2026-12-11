using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;

namespace StreamSphere.Application.Features.Subscriptions.Queries.GetSubscriptionStatus;

// Хендлер статуса подписки: чтение через порт + текущий пользователь.
public sealed class GetSubscriptionStatusHandler
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IChannelRepository _channels;
    private readonly ICurrentUser _currentUser;

    public GetSubscriptionStatusHandler(
        ISubscriptionRepository subscriptions,
        IChannelRepository channels,
        ICurrentUser currentUser)
    {
        _subscriptions = subscriptions;
        _currentUser = currentUser;
        _channels = channels;
    }

    public Task<SubscriptionStatusResponse> Handle(
        GetSubscriptionStatusQuery query,
        CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - userId = _currentUser.UserId — без аутентификации статус «не подписан»;
        //    - subscription = await _subscriptions.GetAsync(userId, query.ChannelId);
        //    - channel = await _channels.GetByIdAsync(query.ChannelId) — счётчик;
        //    - вернуть SubscriptionStatusResponse.
        throw new NotImplementedException("Сценарий GetSubscriptionStatus будет реализован при разработке.");
    }
}
