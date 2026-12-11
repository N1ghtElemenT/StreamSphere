using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// ============================================================================
// Реализация порта IVideoRepository поверх EF Core (после подключения пакета).
// Здесь только техническое обращение к БД — никаких бизнес-правил:
// инварианты живут в Video, сценарии — в Application.
//
// Write-path отличается от read-path (Queries/VideoReadQueries):
//   * возвращается СУЩНОСТЬ целиком — она нужна для change tracking
//     и вызова доменных методов (video.Publish());
//   * отслеживание включено (нет AsNoTracking): изменения применит SaveChanges.
//
// МАКЕТ: EF Core не установлен, методы — заглушки. При подключении класс станет
//   internal sealed class VideoRepository(AppDbContext db) : IVideoRepository
// с примерно такими запросами:
//
//   public async Task<Video?> GetByIdAsync(Guid id, CancellationToken ct) =>
//       await db.Videos.SingleOrDefaultAsync(v => v.Id == id, ct);
//
//   public async Task AddAsync(Video video, CancellationToken ct) =>
//       await db.Videos.AddAsync(video, ct);   // ещё НЕ пишет в БД:
//                                              // фиксация — IUnitOfWork.SaveChangesAsync
//
//   public async Task<PagedResult<Video>> SearchAsync(string? term, int page, int size, CancellationToken ct)
//   {
//       var query = db.Videos.AsNoTracking().Where(v => v.Visibility == VideoVisibility.Public);
//       if (!string.IsNullOrWhiteSpace(term))
//           query = query.Where(v => EF.Functions.ILike(v.Title, $"%{term}%"));
//
//       var total = await query.CountAsync(ct);
//       var items = await query
//           .OrderByDescending(v => v.CreatedAtUtc)
//           .Skip((page - 1) * size).Take(size)
//           .ToListAsync(ct);
//       return new PagedResult<Video>(items, page, size, total);
//   }
//
// Пагинация считается в SQL (COUNT + LIMIT/OFFSET), а не в памяти приложения.
// ============================================================================
internal sealed class VideoRepository : IVideoRepository
{
    public Task<Video?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task AddAsync(Video video, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task<PagedResult<Video>> SearchAsync(
        string? searchTerm,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
