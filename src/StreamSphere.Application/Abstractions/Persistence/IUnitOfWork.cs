namespace StreamSphere.Application.Abstractions.Persistence;

// Unit of Work: единая точка фиксации изменений нескольких репозиториев
// одной транзакцией. Application координирует сохранение через него,
// не зная про DbContext. Реализация — AppDbContext в Infrastructure.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
