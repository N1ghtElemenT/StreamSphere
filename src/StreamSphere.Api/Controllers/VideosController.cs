using Microsoft.AspNetCore.Mvc;
using StreamSphere.Api.Contracts.Videos;
using StreamSphere.Api.Extensions;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Application.Features.Videos.Commands.PublishVideo;
using StreamSphere.Application.Features.Videos.Commands.UploadVideo;
using StreamSphere.Application.Features.Videos.Queries.GetVideoById;
using StreamSphere.Application.Features.Videos.Queries.SearchVideos;

namespace StreamSphere.Api.Controllers;

// ============================================================================
// VideosController — тонкий HTTP-адаптер для трёх show-case сценариев.
// Единственная задача контроллера: HTTP-данные -> Command/Query -> Handler ->
// Result -> HTTP-статус. Никаких бизнес-правил, SQL и работы с файлами.
//
// Порядок действий в каждом методе одинаков:
//   1. Собрать модель сценария из route/query/body/form (см. Contracts/).
//   2. Вызвать Handler напрямую (DI, без MediatR и диспетчеров).
//   3. Превести Result в HTTP через ResultExtensions (или 201 при создании).
//
// Три сценария, показывающих разные пути:
//   * Upload   — multipart/form-data, файл -> IVideoStorage, ответ 201;
//   * Publish  — только Result-статусы, ответ 204/401/403/404/409;
//   * GetById  — read-path через IVideoReadQueries, ответ 200/404.
// ============================================================================
[ApiController]
[Route("api/videos")]
public sealed class VideosController : ControllerBase
{
    private readonly UploadVideoHandler _uploadVideo;
    private readonly PublishVideoHandler _publishVideo;
    private readonly GetVideoByIdHandler _getVideoById;
    private readonly SearchVideosHandler _searchVideos;

    public VideosController(
        UploadVideoHandler uploadVideo,
        PublishVideoHandler publishVideo,
        GetVideoByIdHandler getVideoById,
        SearchVideosHandler searchVideos)
    {
        _uploadVideo = uploadVideo;
        _publishVideo = publishVideo;
        _getVideoById = getVideoById;
        _searchVideos = searchVideos;
    }

    // GET /api/videos?searchTerm=&page=&pageSize= — каталог с пагинацией.
    // Пустой результат — 200 с пустым списком, а не 404: «ничего не найдено
    // по фильтру» — это валидное состояние страницы, а не ошибка запроса.
    [HttpGet]
    public async Task<ActionResult<PagedResult<VideoListItem>>> Search(
        [FromQuery] SearchVideosQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _searchVideos.Handle(query, cancellationToken);
        return Ok(result);
    }

    // GET /api/videos/{id} — show-case B (read-path).
    // Controller не грузит сущность: готовый DTO приходит из IVideoReadQueries.
    // 200 при успехе, 404 из Result.NotFound.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VideoDetailsResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _getVideoById.Handle(new GetVideoByIdQuery(id), cancellationToken);
        return result.ToHttpResult(this);
    }

    // POST /api/videos — show-case C (upload), multipart/form-data: метаданные + файл.
    //
    // Контракт UploadVideoRequest (IFormFile) отличается от команды (Stream):
    // HTTP-тип остаётся в Api. Здесь же начинается «жизнь» файла:
    //   request.File.OpenReadStream() -> UploadVideoCommand -> IVideoStorage.
    // Бинарник уходит в хранилище, в БД останется только storageKey.
    //
    // RequestSizeLimit — ограничение на уровне транспорта (защита от исчерпания
    // памяти), валидация типа/размера — в UploadVideoValidator (Application).
    [HttpPost]
    [RequestSizeLimit(UploadVideoValidator.MaxFileSizeBytes)]
    public async Task<ActionResult<UploadVideoResult>> Upload(
        [FromForm] UploadVideoRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UploadVideoCommand(
            request.ChannelId,
            request.Title,
            request.Description,
            request.File.OpenReadStream(),
            request.File.FileName);

        var result = await _uploadVideo.Handle(command, cancellationToken);

        // Отказы (401/403/404/409) -> единый ProblemDetails,
        // успех -> 201 Created + Location на GET /api/videos/{id}.
        if (!result.IsSuccess)
        {
            return result.ToHttpResult(this);
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value!.VideoId },
            result.Value);
    }

    // POST /api/videos/{id}/publish — show-case A (запись + доменное правило).
    // 204 при успехе; отказы из Result: 401 (нет входа), 403 (не владелец),
    // 404 (нет видео), 409 (DomainRuleException: видео не готово к публикации).
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken)
    {
        var result = await _publishVideo.Handle(new PublishVideoCommand(id), cancellationToken);
        return result.ToHttpResult(this);
    }
}
