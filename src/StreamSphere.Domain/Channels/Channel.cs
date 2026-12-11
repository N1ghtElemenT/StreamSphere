using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;

namespace StreamSphere.Domain.Channels;

// Канал — «личность» автора платформы: владелец, название, счётчик подписчиков.
// Сущность инкапсулирует собственные правила: имя обязательно и ограничено по
// длине, счётчик подписчиков не может уйти в минус. Правило «подписаться на свой
// же канал» здесь проверить нельзя (нужен OwnerId другого агрегата) — оно живёт
// в SubscribeToChannelHandler: правило на стыке нескольких агрегатов — задача
// Application, а не одной сущности.
public sealed class Channel : Entity
{
    public const int NameMaxLength = 100;

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public long SubscriberCount { get; private set; }

    private Channel()
    {
    }

    // Фабрика: владелец обязателен — канал «без хозяина» существовать не может.
    public static Channel Create(Guid ownerId, string name, string? description)
    {
        if (ownerId == Guid.Empty)
        {
            throw new DomainRuleException("Channel owner is required.");
        }

        return new Channel
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = NormalizeName(name),
            Description = NormalizeDescription(description),
            SubscriberCount = 0,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Rename(string newName)
    {
        Name = NormalizeName(newName);
    }

    public void ChangeDescription(string? description)
    {
        Description = NormalizeDescription(description);
    }

    // Счётчик подписчиков — производное состояние: его инкрементирует Handler
    // после успешной подписки. Здесь — только защита от «сломанного» значения:
    // в минус счётчик не уйдёт, даже если Handler ошибётся.
    public void AddSubscriber()
    {
        SubscriberCount++;
    }

    public void RemoveSubscriber()
    {
        if (SubscriberCount == 0)
        {
            throw new DomainRuleException("Subscriber count cannot be negative.");
        }

        SubscriberCount--;
    }

    private static string NormalizeName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainRuleException("Channel name is required.");
        }

        if (trimmed.Length > NameMaxLength)
        {
            throw new DomainRuleException($"Channel name must be {NameMaxLength} characters or fewer.");
        }

        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        var trimmed = description?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }
}
