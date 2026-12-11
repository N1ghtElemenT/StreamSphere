using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Videos.Queries.GetVideoById;

// ============================================================================
// SCENARIOS B: GetVideoById — сквозной пример ПУТИ ЧТЕНИЯ (read-path).
// Полный разбор — docs/request-lifecycle.md.
//
//   Api (VideosController.GetById)
//     -> GetVideoByIdQuery { VideoId }
//     -> GetVideoByIdHandler.Handle              <-- этот класс
//          IVideoReadQueries.GetVideoDetailsAsync   порт чтения
//            -> Infrastructure/Persistence/Queries/VideoReadQueries
//                 LINQ-проекция в VideoDetailsResponse, AsNoTracking, без сущностей
//          <- готовый Response или null
//     <- Result<VideoDetailsResponse> -> ResultExtensions -> 200/404
//
// Почему это ОТДЕЛЬНЫЙ путь, а не репозиторий:
//   * Записи нужна сущность целиком (отслеживание изменений, бизнес-правила);
//   * Чтению нужны 8 полей из двух таблиц — проекция сразу в DTO экономит
//     память, не создаёт лишних объектов и не тащит change tracking.
//   * Read-path не модифицирует данные -> можно AsNoTracking, кэшировать, реплики.
// Репозиторий и read-запросы реализуются в Infrastructure независимо друг от друга.
// ============================================================================
public sealed class GetVideoByIdHandler
{
    private readonly IVideoReadQueries _videoReadQueries;

    public GetVideoByIdHandler(IVideoReadQueries videoReadQueries)
    {
        _videoReadQueries = videoReadQueries;
    }

    public async Task<Result<VideoDetailsResponse>> Handle(
        GetVideoByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Никакой бизнес-логики: только обращение к порту чтения и
        // трансляция «не найдено» через Result (-> HTTP 404 в Api).
        var details = await _videoReadQueries.GetVideoDetailsAsync(query.VideoId, cancellationToken);

        if (details is null)
        {
            return Result<VideoDetailsResponse>.NotFound("Video not found.");
        }

        return Result<VideoDetailsResponse>.Success(details);
    }
}
