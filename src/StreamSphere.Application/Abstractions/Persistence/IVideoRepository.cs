using StreamSphere.Application.Common.Pagination;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Application.Abstractions.Persistence;

// Порт репозитория видео: Application описывает, какие операции нужны сценариям,
// но не знает, как именно они выполняются (EF Core, Dapper, InMemory — деталь
// Infrastructure). Методы названы по задачам use case, а не универсальный CRUD:
// такой интерфейс читается как контракт предметной области.
public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(Video video, CancellationToken cancellationToken = default);

    // Read-path: поиск для каталога. Возвращается доменная сущность —
    // проекция в DTO выполняется в Query-хендлере.
    Task<PagedResult<Video>> SearchAsync(
        string? searchTerm,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
