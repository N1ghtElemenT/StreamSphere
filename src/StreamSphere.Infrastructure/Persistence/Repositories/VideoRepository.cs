using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// ============================================================================
// Реализация порта IVideoRepository поверх EF Core.
// Здесь только техническое обращение к БД — никаких бизнес-правил:
// инварианты живут в Video, сценарии — в Application.
//
// Write-path отличается от read-path (Queries/VideoReadQueries):
//   * возвращается СУЩНОСТЬ целиком — она нужна для change tracking
//     и вызова доменных методов (video.Publish());
//   * отслеживание включено (нет AsNoTracking): изменения применит SaveChanges.
//
// Пагинация считается в SQL (COUNT + LIMIT/OFFSET), а не в памяти приложения.
// Заголовок — Value Object VideoTitle: в WHERE используется приведение
// к string (явный cast через implicit operator), потому что EF Core не
// умеет транслировать обращение к .Value внутри value-converted свойства.
// ============================================================================
internal sealed class VideoRepository(AppDbContext db) : IVideoRepository
{
    public Task<Video?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Videos.SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

    // Ещё НЕ пишет в БД: фиксация — IUnitOfWork.SaveChangesAsync (Handler).
    public async Task AddAsync(Video video, CancellationToken cancellationToken = default) =>
        await db.Videos.AddAsync(video, cancellationToken);

    public async Task<PagedResult<Video>> SearchAsync(
        string? searchTerm,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Нормализация до SQL: иначе page=0 даст отрицательный Skip.
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, PagedResult<Video>.MaxPageSize);

        var query = db.Videos
            .AsNoTracking()
            .Where(v => v.Visibility == VideoVisibility.Public);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm}%";
            query = query.Where(v => EF.Functions.ILike(((string)v.Title), pattern));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            // Стабильная сортировка: CreatedAtUtc может совпадать у нескольких
            // строк — ThenBy(Id) гарантирует, что страницы не «прыгают» между
            // повторными запросами (детерминированный порядок в SQL).
            .OrderByDescending(v => v.CreatedAtUtc)
            .ThenBy(v => v.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Video>(items, page, pageSize, total);
    }
}
