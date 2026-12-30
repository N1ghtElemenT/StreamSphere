using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Channels;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта IChannelRepository (EF Core): только запросы к БД,
// никаких бизнес-правил (они — в Channel и в Handler'ах Application).
internal sealed class ChannelRepository(AppDbContext db) : IChannelRepository
{
    // Write-path: отслеживаемая сущность — Handler может изменить канал
    // (Rename, AddSubscriber...) и зафиксировать через IUnitOfWork.
    public Task<Channel?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Channels.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Channel>> GetByOwnerIdAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default) =>
        await db.Channels
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Channel channel, CancellationToken cancellationToken = default) =>
        await db.Channels.AddAsync(channel, cancellationToken);
}
