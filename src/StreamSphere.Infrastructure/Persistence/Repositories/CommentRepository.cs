using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Domain.Comments;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта ICommentRepository (EF Core).
// Мягкое удаление (IsDeleted) скрыто глобальным фильтром в CommentConfiguration:
// здесь не нужно помнить про него в каждом запросе.
internal sealed class CommentRepository(AppDbContext db) : ICommentRepository
{
    public async Task<PagedResult<Comment>> GetByVideoIdAsync(
        Guid videoId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Нормализация до SQL: иначе page=0 даст отрицательный Skip.
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, PagedResult<Comment>.MaxPageSize);

        var query = db.Comments
            .AsNoTracking()
            .Where(c => c.VideoId == videoId);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            // Стабильная сортировка: ThenBy(Id) не даёт строкам «переезжать»
            // между страницами при одинаковых CreatedAtUtc.
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Comment>(items, page, pageSize, total);
    }

    public async Task AddAsync(Comment comment, CancellationToken cancellationToken = default) =>
        await db.Comments.AddAsync(comment, cancellationToken);
}
