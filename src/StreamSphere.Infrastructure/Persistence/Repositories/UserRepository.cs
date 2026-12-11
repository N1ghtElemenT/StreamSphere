using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Shared.ValueObjects;
using StreamSphere.Domain.Users;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта IUserRepository (EF Core). МАКЕТ: заглушки методов.
// Здесь же при подключении Identity появится хэширование паролей —
// техническая деталь, скрытая за портами Application.
internal sealed class UserRepository : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
