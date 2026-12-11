using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Application.Features.Videos.Queries.GetVideoById;
using StreamSphere.Application.Features.Videos.Queries.SearchVideos;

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
// change tracking, навигационные свойства и риск «случайного» сохранения».
//
// МАКЕТ: EF Core не установлен, методы — заглушки. При подключении класс станет
//   internal sealed class VideoReadQueries(AppDbContext db) : IVideoReadQueries
// с проекцией напрямую в Response — сущность Video вообще не создаётся:
//
//   public async Task<VideoDetailsResponse?> GetVideoDetailsAsync(Guid id, CancellationToken ct) =>
//       await db.Videos
//           .AsNoTracking()                       // не отслеживать: читаем и забываем
//           .Where(v => v.Id == id)
//           .Select(v => new VideoDetailsResponse(
//               v.Id, v.Title.Value, v.Description, v.ChannelId,
//               v.Channel.Name,                    // join к каналу — один SQL-запрос
//               v.Status.ToString(), v.ViewCount, v.CreatedAtUtc))
//           .SingleOrDefaultAsync(ct);            // null -> Result.NotFound -> 404
//
//   public async Task<PagedResult<VideoListItem>> SearchAsync(string? term, int page, int size, CancellationToken ct)
//   {
//       var query = db.Videos.AsNoTracking();
//       if (!string.IsNullOrWhiteSpace(term))
//           query = query.Where(v => EF.Functions.ILike(v.Title.Value, $"%{term}%"));
//
//       var total = await query.CountAsync(ct);
//       var items = await query
//           .OrderByDescending(v => v.CreatedAtUtc)
//           .Skip((page - 1) * size).Take(size)
//           .Select(v => new VideoListItem(v.Id, v.Title.Value, v.Channel.Name,
//               v.Duration, v.ViewCount, v.CreatedAtUtc))
//           .ToListAsync(ct);
//       return new PagedResult<VideoListItem>(items, page, size, total);
//   }
// ============================================================================
internal sealed class VideoReadQueries : IVideoReadQueries
{
    public Task<VideoDetailsResponse?> GetVideoDetailsAsync(
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task<PagedResult<VideoListItem>> SearchAsync(
        string? searchTerm,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
