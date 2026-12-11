using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Abstractions.Storage;
using StreamSphere.Application.Common.Exceptions;
using StreamSphere.Application.Common.Results;
using StreamSphere.Domain.Shared.ValueObjects;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Application.Features.Videos.Commands.UploadVideo;

// ============================================================================
// SCENARIOS C: UploadVideo — самый подробный пример записи в проекте.
// Путь запроса (полный разбор — docs/request-lifecycle.md):
//
//   Api (VideosController.Upload)
//     -> UploadVideoCommand { ChannelId, Title, Description, Stream, FileName }
//     -> UploadVideoHandler.Handle            <-- этот класс
//          1. UploadVideoValidator            (входные данные -> 400)
//          2. ICurrentUser                    (идентичность -> 401)
//          3. IChannelRepository              (ресурсная авторизация -> 403/404)
//          4. IVideoStorage.SaveAsync         (бинарник -> хранилище, ключ в БД)
//          5. Video.Create                    (бизнес-правила Domain -> 409)
//          6. IVideoRepository.AddAsync       (метаданные -> сессия БД)
//          7. IUnitOfWork.SaveChangesAsync     (фиксация транзакции)
//     <- Result<UploadVideoResult>            -> ResultExtensions -> 201/401/403/404/409
//
// Ключевая идея сценария: бинарный файл и метаданные хранятся РАЗНО.
// В PostgreSQL — строка Video с storageKey (ссылка), в S3/MinIO/локальном
// диске — сам файл. Так БД остаётся лёгкой, файлы бэкапятся и отдаются
// напрямую через CDN, а смена хранилища не трогает ни одну таблицу.
//
// Handler — обычный класс (без интерфейса и без посредника вроде MediatR):
// регистрируется в Application/DependencyInjection.cs и вызывается контроллером
// напрямую. Никаких HTTP-кодов здесь нет — только Result.
// ============================================================================
public sealed class UploadVideoHandler
{
    private readonly IVideoRepository _videos;
    private readonly IChannelRepository _channels;
    private readonly IVideoStorage _storage;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UploadVideoValidator _validator;

    public UploadVideoHandler(
        IVideoRepository videos,
        IChannelRepository channels,
        IVideoStorage storage,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        UploadVideoValidator validator)
    {
        _videos = videos;
        _channels = channels;
        _storage = storage;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<UploadVideoResult>> Handle(
        UploadVideoCommand command,
        CancellationToken cancellationToken)
    {
        // 1. ВХОДНАЯ ВАЛИДАЦИЯ — до всякой работы с внешними системами.
        //    Плохой запрос не должен стоить ни одного обращения к БД/хранилищу.
        var errors = _validator.Validate(command);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors); // -> GlobalExceptionHandler -> 400
        }

        // 2. ИДЕНТИЧНОСТЬ — берём из ICurrentUser (claims токена), а НЕ из тела
        //    запроса: клиент может прислать чужой UserId, клейм подделать нельзя.
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return Result<UploadVideoResult>.Unauthorized("Sign in to upload videos.");
        }

        // 3. РЕСУРСНАЯ АВТОРИЗАЦИЯ (BOLA): загружать видео может только владелец
        //    канала. Здесь Application сводит два агрегата (Video -> Channel),
        //    Domain этого делать не должен.
        var channel = await _channels.GetByIdAsync(command.ChannelId, cancellationToken);
        if (channel is null)
        {
            return Result<UploadVideoResult>.NotFound("Channel not found.");
        }

        if (channel.OwnerId != userId.Value)
        {
            return Result<UploadVideoResult>.Forbidden("You do not own this channel.");
        }

        // 4. ТЕХНИЧЕСКАЯ ОПЕРАЦИЯ — файл уходит в хранилище через порт IVideoStorage.
        //    Application не знает, это S3 или локальный диск: замена реализации
        //    в DI не меняет ни одной строки здесь.
        var storageKey = await _storage.SaveAsync(command.Content, command.FileName, cancellationToken);

        try
        {
            // 5. ДОМЕННЫЕ ПРАВИЛА — Video.Create нормализует заголовок (VideoTitle),
            //    проверяет канал/файл/длительность. Нарушение ->
            //    DomainRuleException -> GlobalExceptionHandler -> 409.
            var video = Video.Create(
                channelId: channel.Id,
                title: VideoTitle.Create(command.Title),
                description: command.Description,
                storageKey: storageKey,
                // Длительность при загрузке неизвестна: её определит фоновая
                // обработка (транскодирование) и вызовет video.MarkAsReadyForPublication().
                duration: TimeSpan.Zero);

            // 6. СОХРАНЕНИЕ МЕТАДАННЫХ — репозиторий кладёт сущность в сессию DbContext,
            //    но ещё не пишет в БД: изменения фиксируются одной транзакцией на шаге 7.
            await _videos.AddAsync(video, cancellationToken);

            // 7. UNIT OF WORK — Application просит «сохрани всё разом», Infrastructure
            //    (AppDbContext) превращает это в один SaveChanges/одну транзакцию SQL.
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<UploadVideoResult>.Success(
                new UploadVideoResult(video.Id, video.Status.ToString()));
        }
        catch
        {
            // Файловое хранилище не участвует в транзакции БД: если сохранение
            // метаданных упало, файл остался бы «сиротой». В production здесь
            // компенсирующее удаление (IVideoStorage.DeleteAsync) — классический
            // паттерн «две фазы» для неатомарных внешних систем.
            await _storage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }
    }
}
