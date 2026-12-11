using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Videos.Commands.PublishVideo;

// ============================================================================
// SCENARIOS A: PublishVideo — сквозной пример «Api -> Application -> Domain ->
// Infrastructure -> HTTP». Полный разбор — docs/request-lifecycle.md.
//
//   Api (VideosController.Publish)
//     -> PublishVideoCommand { VideoId }
//     -> PublishVideoHandler.Handle               <-- этот класс
//          1. ICurrentUser.UserId                  идентичность        -> 401
//          2. IVideoRepository.GetByIdAsync        нашли сущность      -> 404
//          3. IChannelRepository + OwnerId         ресурсная авторизация -> 403
//          4. Video.Publish()                      бизнес-правило Domain -> 409
//          5. IUnitOfWork.SaveChangesAsync         фиксация (EF Core)
//     <- Result -> ResultExtensions.ToHttpResult   -> 204/401/403/404/409
//
// Что здесь НЕТ и почему:
//   * нет HTTP-кодов — Handler не знает про ASP.NET Core (переиспользуем из
//     очереди/хаба/консоли, тестируется без веб-хоста);
//   * нет if (status == Draft) — правило «нельзя опубликовать неготовое»
//     инкапсулировано в Video.Publish(), а не размазано по слоям;
//   * нет DbContext — сохранение идёт через порт IUnitOfWork.
// ============================================================================
public sealed class PublishVideoHandler
{
    private readonly IVideoRepository _videos;
    private readonly IChannelRepository _channels;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public PublishVideoHandler(
        IVideoRepository videos,
        IChannelRepository channels,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _videos = videos;
        _channels = channels;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(PublishVideoCommand command, CancellationToken cancellationToken)
    {
        // 1. ИДЕНТИЧНОСТЬ. Токен -> claims -> ICurrentUser. Тело запроса с UserId
        //    не читаем в принципе: подделать его проще, чем подпись токена.
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return Result.Unauthorized("Sign in to publish videos.");
        }

        // 2. ПОИСК СУЩНОСТИ через write-путь: для изменения нужна отслеживаемая
        //    сущность целиком (change tracking EF Core), а не DTO-проекция.
        var video = await _videos.GetByIdAsync(command.VideoId, cancellationToken);
        if (video is null)
        {
            return Result.NotFound("Video not found.");
        }

        // 3. РЕСУРСНАЯ АВТОРИЗАЦИЯ: публиковать может только владелец канала,
        //    которому принадлежит видео. 403 («нет прав»), а не 404 («нет ресурса»):
        //    сокрытие существования ресурса не даёт здесь ничего, а сбивает клиента.
        var channel = await _channels.GetByIdAsync(video.ChannelId, cancellationToken);
        if (channel is null)
        {
            return Result.NotFound("Channel not found.");
        }

        if (channel.OwnerId != userId.Value)
        {
            return Result.Forbidden("Only the channel owner can publish this video.");
        }

        // 4. БИЗНЕС-ПРАВИЛО в Domain: Video.Publish() сам проверит статус
        //    (ReadyForPublication) и бросит DomainRuleException, если видео не
        //    готово. Нарушение -> GlobalExceptionHandler -> HTTP 409 Conflict.
        //    Здесь нет try/catch: правило нарушено — это не «неожиданность»,
        //    а штатный отказ сценария, который Api транслирует единообразно.
        video.Publish();

        // 5. UNIT OF WORK: одно место фиксации. Если участвуют несколько
        //    репозиториев — они делят одну сессию (один AppDbContext на запрос),
        //    поэтому SaveChanges закрывает их всех одной транзакцией.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
