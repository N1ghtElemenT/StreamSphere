using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;

namespace StreamSphere.Domain.Subscriptions;

// Подписка пользователя на канал. Доменный инвариант агрегата: подписка
// «пользователь -> канал» должна быть осмысленной (оба идентификатора заданы,
// подписка не «на самого себя» через канал, который человек ведёт сам).
//
// Проверка «подписаться на собственный канал» требует OwnerId канала —
// второго агрегата, поэтому она выполняется в SubscribeToChannelHandler:
// Application умеет свести два агрегата, Domain — нет (и не должен).
// Проверка «уже подписан?» требует доступа к БД — это тоже задача Handler'а
// (результат -> Result.Conflict -> HTTP 409).
public sealed class Subscription : Entity
{
    public Guid SubscriberId { get; private set; }

    public Guid ChannelId { get; private set; }

    private Subscription()
    {
    }

    public static Subscription Create(Guid subscriberId, Guid channelId)
    {
        if (subscriberId == Guid.Empty)
        {
            throw new DomainRuleException("Subscriber is required.");
        }

        if (channelId == Guid.Empty)
        {
            throw new DomainRuleException("Channel is required.");
        }

        return new Subscription
        {
            Id = Guid.NewGuid(),
            SubscriberId = subscriberId,
            ChannelId = channelId,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    // Точка сравнения для проверки дубликатов в Handler'е:
    // подписка определяется парой (SubscriberId, ChannelId).
    public bool Matches(Guid subscriberId, Guid channelId) =>
        SubscriberId == subscriberId && ChannelId == channelId;
}
