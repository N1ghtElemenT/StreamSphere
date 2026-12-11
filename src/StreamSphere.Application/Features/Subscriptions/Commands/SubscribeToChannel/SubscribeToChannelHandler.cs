using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Subscriptions.Commands.SubscribeToChannel;

// Handler подписки: ищет существующую подписку (идемпотентность/конфликт),
// создаёт новую через доменное правило и обновляет счётчик канала.
// Отказы возвращаются через Result (404/409). Тело — макет.
public sealed class SubscribeToChannelHandler
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly IChannelRepository _channels;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public SubscribeToChannelHandler(
        ISubscriptionRepository subscriptions,
        IChannelRepository channels,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _subscriptions = subscriptions;
        _channels = channels;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public Task<Result> Handle(SubscribeToChannelCommand command, CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - userId = _currentUser.UserId ?? отказ (401);
        //    - channel = await _channels.GetByIdAsync(command.ChannelId) — иначе 404;
        //    - существующая подписка -> Result.Conflict() (повторная подписка);
        //    - создание Subscription + обновление SubscriberCount канала;
        //    - _unitOfWork.SaveChangesAsync.
        throw new NotImplementedException("Сценарий SubscribeToChannel будет реализован при разработке.");
    }
}
