using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Domain.Shared.ValueObjects;
using StreamSphere.Domain.Users;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта IUserRepository (EF Core).
// Здесь же при подключении Identity появится хэширование паролей —
// техническая деталь, скрытая за портами Application.
internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Users.SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    // Email — Value Object: сравнение идёт по строке-колонке через cast
    // (обращение к .Value внутри value-converted свойства EF не транслирует).
    public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default) =>
        db.Users.SingleOrDefaultAsync(u => ((string)u.Email) == email.Value, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await db.Users.AddAsync(user, cancellationToken);
}
