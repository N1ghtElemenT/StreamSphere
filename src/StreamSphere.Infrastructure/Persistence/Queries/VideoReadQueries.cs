using Microsoft.EntityFrameworkCore;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Application.Features.Videos.Queries.GetVideoById;
using StreamSphere.Application.Features.Videos.Queries.SearchVideos;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence.Queries;

// ============================================================================
// Read-path адаптер: оптимизированные запросы каталога с проекцией в DTO.
// Отдельно от репозиториев, потому что здесь нет change tracking и доменных
// сущностей — только Select нужных полей (AsNoTracking, пагинация в SQL).
//
// ЗАЧЁМ ОТДЕЛЬНО ОТ РЕПОЗИТОРИЯ (см. docs/persistence-and-ef-core.md):
//   Репозиторий  -> «дать сущность, чтобы изменить» (write-path)
//   Read-запросы -> «дать ровно те поля, что нужны экрану» (read-path)
// Смешивать их нельзя: тогда каждый просмотр страницы тащит за собой
// change tracking, навигационные свойства и риск «случайного сохранения».
//
// Заголовок (Value Object VideoTitle) в запросах приводится к string через
// cast: EF Core не транслирует обращение к .Value внутри value-converted
// свойства, а приведение к типу колонки — штатный механизм.
// ============================================================================
internal sealed class VideoReadQueries(AppDbContext db) : IVideoReadQueries
{
    public Task<VideoDetailsResponse?> GetVideoDetailsAsync(
        Guid videoId,
        CancellationToken cancellationToken = default) =>
        db.Videos
            .AsNoTracking()                       // не отслеживать: читаем и забываем
            .Where(v => v.Id == videoId)
            .Select(v => new VideoDetailsResponse( // сущность НЕ создаётся
                v.Id,
                ((string)v.Title),
                v.Description,
                v.ChannelId,
                v.Channel!.Name,                  // join к каналу — один SQL-запрос
                v.Status.ToString(),
                v.ViewCount,
                v.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken); // null -> Result.NotFound -> 404

    public async Task<PagedResult<VideoListItem>> SearchAsync(
        string? searchTerm,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Нормализация до SQL: иначе page=0 даст отрицательный Skip.
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, PagedResult<VideoListItem>.MaxPageSize);

        var query = db.Videos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm}%";
            query = query.Where(v => EF.Functions.ILike(((string)v.Title), pattern));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            // Стабильная сортировка (см. VideoRepository.SearchAsync):
            // ThenBy(Id) исключает «прыжки» строк между страницами при
            // одинаковых CreatedAtUtc. Сортировка — строго ДО Skip/Take.
            .OrderByDescending(v => v.CreatedAtUtc)
            .ThenBy(v => v.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VideoListItem(
                v.Id,
                ((string)v.Title),
                v.Channel!.Name,
                v.Duration,
                v.ViewCount,
                v.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<VideoListItem>(items, page, pageSize, total);
    }
}
