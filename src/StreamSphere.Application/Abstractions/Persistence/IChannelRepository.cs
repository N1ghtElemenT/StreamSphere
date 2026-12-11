using StreamSphere.Domain.Channels;

namespace StreamSphere.Application.Abstractions.Persistence;

// Порт репозитория каналов. Задачи сценариев: найти канал для просмотра,
// найти каналы владельца, добавить новый. Реализация — в Infrastructure.
public interface IChannelRepository
{
    Task<Channel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Channel>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default);

    Task AddAsync(Channel channel, CancellationToken cancellationToken = default);
}
