using StreamSphere.Domain.Shared.ValueObjects;
using StreamSphere.Domain.Users;

namespace StreamSphere.Application.Abstractions.Persistence;

// Порт репозитория пользователей. Email ищется по Value Object —
// типы предметной области не утекают в SQL-строки на уровне контракта.
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);
}
