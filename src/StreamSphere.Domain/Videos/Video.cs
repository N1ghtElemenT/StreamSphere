using StreamSphere.Domain.Channels;
using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;
using StreamSphere.Domain.Shared.ValueObjects;
using StreamSphere.Domain.Videos.Events;

namespace StreamSphere.Domain.Videos;

// Video — центральный агрегат видеоплатформы. Здесь живут бизнес-правила
// предметной области: нельзя опубликовать видео, не готовое к публикации;
// статус переходит только по разрешённой схеме; заголовок валиден по длине.
//
// РАЗДЕЛЕНИЕ ОТВЕТСТВЕННОСТИ (ключевое для всего проекта):
//   * Domain (этот класс)  — корректность СОБСТВЕННОГО состояния: статусы,
//     длина заголовка, инварианты одной сущности. Нарушение -> DomainRuleException.
//   * Application (Handler) — оркестрация сценария: нашли видео, проверили,
//     что текущий пользователь владелец канала (ресурсная авторизация),
//     вызвали Publish(), сохранили через IUnitOfWork.
//   * Infrastructure       — физическое сохранение изменений (EF Core).
//
// Сущность не знает ни про EF Core, ни про HTTP — только про предметную область.
public sealed class Video : Entity
{
    // Схема переходов статусов (инвариант агрегата):
    //   Draft -> Processing -> ReadyForPublication -> Published
    //   Processing -> Rejected (модерация), Rejected -> Processing (повторная подача)
    // Любое другое движение запрещено и проверяется ниже.

    public Guid ChannelId { get; private set; }

    // Заголовок — Value Object: длина и пустота проверяются при создании,
    // а не «где-нибудь ещё». См. Shared/ValueObjects/VideoTitle.
    public VideoTitle Title { get; private set; }

    public string? Description { get; private set; }

    // Ключ объекта в хранилище (S3/MinIO/локальный диск), а не сам файл:
    // бинарные данные лежат во внешнем storage, в БД — только ссылка (см. UploadVideo).
    public string StorageKey { get; private set; } = string.Empty;

    public TimeSpan Duration { get; private set; }

    public VideoStatus Status { get; private set; }

    public VideoVisibility Visibility { get; private set; }

    public long ViewCount { get; private set; }

    // Причина отказа модерации: заполняется только Reject(), чтобы
    // причина отказа не могла «потеряться» где-то вне сущности.
    public string? RejectionReason { get; private set; }

    // Причина блокировки: заполняется только Block(), аналогично RejectionReason.
    public string? BlockReason { get; private set; }

    // Ссылка на канал-владельца (агрегат Channel). Нужна для read-проекций
    // («имя канала» на странице видео): EF выполняет JOIN в SQL, сущность
    // Channel при этом не материализуется отдельно. Создание канала —
    // не задача Video.
    public Channel? Channel { get; private set; }

    // Приватный конструктор — для materialization EF Core при выбранном mapping.
    private Video()
    {
    }

    // Фабричный метод создания: собирает инварианты в одном месте.
    // Новое видео всегда Draft + Private — публичным его делает отдельное действие.
    // Файл может быть ещё не привязан: storageKey пуст до AttachMedia(...)
    // (правило «нельзя опубликовать без файла» проверяет Publish()).
    public static Video Create(
        Guid channelId,
        VideoTitle title,
        string? description,
        string storageKey,
        TimeSpan duration)
    {
        if (channelId == Guid.Empty)
        {
            throw new DomainRuleException("Channel is required.");
        }

        if (duration < TimeSpan.Zero)
        {
            throw new DomainRuleException("Video duration cannot be negative.");
        }

        return new Video
        {
            ChannelId = channelId,
            Title = title,
            Description = NormalizeDescription(description),
            StorageKey = storageKey?.Trim() ?? string.Empty,
            Duration = duration,
            Status = VideoStatus.Draft,
            Visibility = VideoVisibility.Private
        };
    }

    // Привязка медиафайла к видео (или замена ещё не опубликованного файла):
    // ключ возвращается файловым хранилищем (IVideoStorage.SaveAsync), в БД
    // остаётся только ссылка. Опубликованное или заблокированное видео
    // перепривязать нельзя — инвариант агрегата.
    public void AttachMedia(string storageKey, TimeSpan duration)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new DomainRuleException("Video file is required.");
        }

        if (duration < TimeSpan.Zero)
        {
            throw new DomainRuleException("Video duration cannot be negative.");
        }

        if (Status == VideoStatus.Published)
        {
            throw new DomainRuleException("Cannot replace the file of a published video.");
        }

        if (Status == VideoStatus.Blocked)
        {
            throw new DomainRuleException("Cannot attach a file to a blocked video.");
        }

        StorageKey = storageKey.Trim();
        Duration = duration;
    }

    // --- Переходы статуса: единственные легальные способы менять Status ---

    // Черновик отправлен на транскодирование/обработку.
    public void StartProcessing()
    {
        if (Status != VideoStatus.Draft && Status != VideoStatus.Rejected)
        {
            throw new DomainRuleException("Only a draft (or a rejected video) can be sent for processing.");
        }

        Status = VideoStatus.Processing;
        RejectionReason = null;
    }

    // Обработка завершена — видео готово к публикации.
    public void MarkAsReadyForPublication()
    {
        if (Status != VideoStatus.Processing)
        {
            throw new DomainRuleException("Only a video that is being processed can become ready.");
        }

        Status = VideoStatus.ReadyForPublication;
    }

    // Публикация: центральное правило продукта. Нарушение ->
    // DomainRuleException -> HTTP 409 (см. Api/GlobalExceptionHandler).
    // Порядок проверок — от специфичного к общему:
    //   1) заблокированное видео не публикуется ни при каких условиях;
    //   2) без привязанного файла (StorageKey) публиковать нечего;
    //   3) конвейер обработки должен быть пройден (ReadyForPublication).
    // Здесь же (после смены статуса) поднималось бы доменное событие
    // VideoPublished (см. Events/VideoPublished.cs): «факт свершился».
    public void Publish()
    {
        if (Status == VideoStatus.Blocked)
        {
            throw new DomainRuleException("A blocked video cannot be published.");
        }

        if (string.IsNullOrWhiteSpace(StorageKey))
        {
            throw new DomainRuleException("A video file must be attached before publication.");
        }

        if (Status != VideoStatus.ReadyForPublication)
        {
            throw new DomainRuleException("Video is not ready for publication.");
        }

        Status = VideoStatus.Published;
    }

    // Отказ модератора: опубликованное или заблокированное видео отклонить нельзя.
    public void Reject(string reason)
    {
        if (Status is VideoStatus.Published or VideoStatus.Blocked)
        {
            throw new DomainRuleException("A published or blocked video cannot be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainRuleException("Rejection reason is required.");
        }

        Status = VideoStatus.Rejected;
        RejectionReason = reason.Trim();
    }

    // Блокировка модератором: запрещает публикацию и дальнейшие изменения
    // контента до разблокировки. Причина обязательна — модерация обязана
    // объяснять свои решения (и автору, и в аудите).
    public void Block(string reason)
    {
        if (Status == VideoStatus.Blocked)
        {
            throw new DomainRuleException("Video is already blocked.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainRuleException("Block reason is required.");
        }

        Status = VideoStatus.Blocked;
        BlockReason = reason.Trim();
    }

    // Разблокировка: видео возвращается в Draft — конвейер обработки
    // (StartProcessing -> ... -> Publish) должен быть пройден заново.
    public void Unblock()
    {
        if (Status != VideoStatus.Blocked)
        {
            throw new DomainRuleException("Video is not blocked.");
        }

        Status = VideoStatus.Draft;
        BlockReason = null;
    }

    // --- Изменения контента ---

    // Переименование: тот же VO-валидатор, что и при создании —
    // правило длины не дублируется, оно одно на все способы задать заголовок.
    public void Rename(VideoTitle newTitle)
    {
        if (Status == VideoStatus.Processing)
        {
            throw new DomainRuleException("Cannot rename a video while it is processing.");
        }

        Title = newTitle;
    }

    // Смена видимости (Public/Unlisted/Private) — только среди легальных значений.
    public void ChangeVisibility(VideoVisibility visibility)
    {
        if (Status != VideoStatus.Published && visibility == VideoVisibility.Public)
        {
            throw new DomainRuleException("Only a published video can be made public.");
        }

        Visibility = visibility;
    }

    // Увеличение счётчика просмотров — бизнес-операция над агрегатом.
    public void IncrementViewCount()
    {
        ViewCount++;
    }

    // Проверка «готово ли к публикации» вынесена отдельно, чтобы Application
    // могла вернуть понятный Result (например, подсказку UI) без try/catch.
    public bool IsReadyForPublication => Status == VideoStatus.ReadyForPublication;

    private static string? NormalizeDescription(string? description)
    {
        var trimmed = description?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }
}
