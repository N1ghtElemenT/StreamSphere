using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Subscriptions.Commands.UnsubscribeFromChannel;

// Handler отписки: находит подписку текущего пользователя, удаляет её
// и уменьшает счётчик канала. Тело — макет.
public sealed class UnsubscribeFromChannelHandler
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UnsubscribeFromChannelHandler(
        ISubscriptionRepository subscriptions,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _subscriptions = subscriptions;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public Task<Result> Handle(UnsubscribeFromChannelCommand command, CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - userId = _currentUser.UserId ?? отказ (401);
        //    - subscription = await _subscriptions.GetAsync(userId, command.ChannelId);
        //    - if (subscription is null) return Result.NotFound() (уже отписан);
        //    - _subscriptions.RemoveAsync + обновление счётчика + SaveChanges.
        throw new NotImplementedException("Сценарий UnsubscribeFromChannel будет реализован при разработке.");
    }
}
