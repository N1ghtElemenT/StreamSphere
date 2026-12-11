using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Channels;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта IChannelRepository (EF Core). МАКЕТ: заглушки методов.
internal sealed class ChannelRepository : IChannelRepository
{
    public Task<Channel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task<IReadOnlyList<Channel>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task AddAsync(Channel channel, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
