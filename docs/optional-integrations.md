# Опциональные интеграции: SignalR, AI, фоновые задачи, почта, S3, Redis

Файл отвечает на вопрос: **«как в эту архитектуру встают внешние штуки —
realtime, AI, очереди?»** Общий принцип один: **назначение определяет слой,
а не технология.** WebSocket, AI API и cron-расписание — это «как»;
«что должно произойти» всегда в Domain/Application.

Здесь показано правильное место и связи. Полную реализацию делать не нужно —
в макете часть компонентов намеренно заглушки.

---

## 1. SignalR / чат

### Карта файлов

```
Api/Hubs/ChatHub.cs                                  транспорт: WebSocket, группы, рассылка
Application/Features/Chat/
   SendMessage/SendMessageCommand|Handler|Result    сценарий отправки
   GetRecentMessages/GetRecentMessagesQuery|Handler  сценарий получения истории
Application/Abstractions/Chat/IChatMessageStore.cs   порт хранения (+ модель ChatMessage)
Infrastructure/Chat/InMemoryChatMessageStore.cs      реализация хранения
```

### Кто что делает

```
Браузер (signalR-клиент)
   │  method "SendMessage(roomId, text)"
   ▼
ChatHub.SendMessage                          ← Api: только транспорт
   │  new SendMessageCommand(roomId, text)
   ▼
SendMessageHandler.Handle                    ← Application: правила и порядок
   │  ICurrentUser (автор из токена соединения)
   │  IChatMessageStore.AddAsync             ← Infrastructure: сохранение
   ▼
ChatHub: Clients.Group("room:{id}").SendAsync("ReceiveMessage", ...)   ← рассылка
```

### Правила

1. **Hub не содержит бизнес-логики.** Он разбирает аргументы, зовёт Handler и
   рассылает результат. Иначе логика перестаёт быть переиспользуемой.
2. **Автор берётся из токена соединения**, а не из аргументов метода —
   иначе клиент сможет писать «от чужого имени».
3. **Сценарии — в Application** (`Features/Chat/...`), хранение — порт в
   `Abstractions/Chat/`. Hub вызывает Handler так же, как контроллер.
4. **`RoomId` — параметр транспорта** (query string при подключении, аргумент
   метода при отправке); в Command он попадает как данные сценария.
5. **SignalR не требует NuGet** — входит в shared framework ASP.NET Core.

### Что можно добавить потом (без нарушения границ)

- `Authorization` на Hub: `[Authorize]` после подключения JWT-схемы;
- историю через `IVideoReadQueries`-подобный read-path в PostgreSQL;
- presence («кто в комнате») — через `IChatNotifier`-порт в `Abstractions`,
  реализация в Infrastructure, рассылка — в Hub;
- уведомления в UI о новых сообщениях поверх `ICacheService`/очереди.

---

## 2. AI

### Карта файлов

```
Application/Features/...                    AI-сценарий (use case), обычный Handler
Application/Abstractions/Ai/IAiTextModerator.cs   порт + AiModerationResult
Infrastructure/Ai/StubAiTextModerator.cs          адаптер провайдера (заглушка)
```

### Правила

1. **Сценарий решает «что делать с вердиктом»**, провайдер — только «проверь».
   Например, Handler загрузки видео может после создания вызвать
   `IAiTextModerator.ModerateTextAsync(title)` и при `IsAllowed == false`
   вернуть `Result.Conflict(reason)` (409) или поставить статус
   `Rejected` через `video.Reject(reason)`.
2. **Порт умеренный.** В интерфейсе нет `Model`, `Temperature`, `Prompt` —
   это детали конкретного провайдера. Порт описывает надобность:
   «проверь текст».
3. **Порог отказа — в сценарии.** «AI сказал, что можно» ≠ «можно»:
   окончательное решение принимает Domain/Application по своим правилам.
4. **Смена провайдера = замена класса в DI.** OpenAI, Anthropic, локальная
   модель — один и тот же `IAiTextModerator`.
5. **Секреты API-ключей** — только в переменных окружения/secret store.
6. **Стоимость и таймауты.** Внешний вызов — сетевой: ставьте таймаут,
   кэшируйте повторы (`ICacheService`), при сбое провайдера деградируйте
   мягко (пропустить/отправить на ручную модерацию), а не роняйте HTTP-запрос.

Пример размещения сценария (пока не реализован — для ориентира):

```
Application/Features/Videos/Commands/ModerateVideo/
   ModerateVideoCommand.cs      { VideoId, Decision: Approve|Reject, Reason }
   ModerateVideoHandler.cs      IVideoRepository -> video.Reject(...) / MarkAsReady...
   ModerateVideoResult.cs
```

Это обычный Handler: ровно тот же шаблон, что у `PublishVideo`.

---

## 3. Фоновые задачи (Background Jobs)

### Карта файлов

```
Application/Abstractions/BackgroundJobs/IBackgroundJobQueue.cs   порт очереди
Application/Features/...                   сценарии, которые СТАВЯТ задачи
Infrastructure/BackgroundJobs/InMemoryBackgroundJobQueue.cs       очередь (МАКЕТ)
(host) BackgroundService / Hangfire / Quartz                     ВЫПОЛНЕНИЕ
```

### Разделение ответственности

| Вопрос | Кто отвечает |
|---|---|
| Что нужно сделать («транскодировать видео N») | Application: сценарий кладёт задачу в `IBackgroundJobQueue` |
| Как запускать, перезапускать, повторять, по расписанию | Infrastructure/host: `BackgroundService`, Hangfire, Quartz, cron |
| Как обработать результат (сменить статус видео) | Снова Application: обычный Handler `CompleteTranscoding`, вызываемый воркером |

```csharp
// Внутри UploadVideoHandler (когда очередь будет подключена):
await _queue.EnqueueAsync(
    jobName: "video.transcode",
    payload: JsonSerializer.Serialize(new { videoId = video.Id }),
    cancellationToken);
// Пользователь сразу получает 201; статус станет ReadyForPublication,
// когда воркер вызовет video.MarkAsReadyForPublication() и сохранит изменения.
```

Ключевая мысль: **фоновая задача — не отдельный вид логики.** Это тот же
Application-Handler, только запускаемый не HTTP-запросом, а воркером.
Поэтому сценарий транскодирования лежит в `Features/`, а не «где-нибудь в
Infrastructure».

`InMemoryBackgroundJobQueue` в макете принимает задачи, но потребителя не
запускает — это осознанная заглушка (см. комментарии в классе).

---

## 4. Почта

```
Application/Abstractions/Email/IEmailSender.cs   порт
Infrastructure/Email/SmtpEmailSender.cs          SMTP-адаптер (МАКЕТ)
Application/Features/Users/...                   сценарий «отправить письмо»
```

- Application знает «что отправить», но не SMTP/SES/SendGrid.
- Письмо почти всегда уходит **после** фиксации изменений и **через**
  `IBackgroundJobQueue`: сбой почты не должен откатывать регистрацию.
- Письмо — часть сценария, а не самостоятельный «сервис»: регистрация сама
  решает, что отправить подтверждение.

---

## 5. S3/MinIO и Redis: как подключить, не трогая сценарии

Оба случая — чистый Dependency Inversion, уже показанный в макете:

| Порт | dev-реализация | prod-реализация | Переключение |
|---|---|---|---|
| `IVideoStorage` | `LocalFileStorage` | `S3FileStorage` | одна строка в `Infrastructure/DependencyInjection.cs` |
| `ICacheService` | `NullCacheService` | `RedisCacheService` | то же |

```csharp
// до:
services.AddScoped<IVideoStorage, LocalFileStorage>();
// после (S3 SDK ставится ТОЛЬКО в Infrastructure):
services.AddScoped<IVideoStorage, S3FileStorage>();
```

Ни один Handler не меняется — они видят только порт.

**Когда оправдан Redis:** несколько инстансов приложения (in-memory кэш у
каждый свой), общая очередь, дорогие запросы с высокой частотой.
**Когда не нужен:** один процесс и редкие запросы — хватит `MemoryCache`.

**Кэширование в сценарии** (пример для `GetVideoByIdHandler`):

```csharp
var key = $"video:details:{query.VideoId}";
var cached = await _cache.GetAsync<VideoDetailsResponse>(key, ct);
if (cached is not null) return Result<VideoDetailsResponse>.Success(cached);

var details = await _videoReadQueries.GetVideoDetailsAsync(query.VideoId, ct);
if (details is null) return Result<VideoDetailsResponse>.NotFound();

await _cache.SetAsync(key, details, TimeSpan.FromMinutes(5), ct);
return Result<VideoDetailsResponse>.Success(details);
```

Инвалидация — после изменения сущности (`PublishVideoHandler` →
`_cache.RemoveAsync(key)`). Порядок: сначала `SaveChanges`, потом удаление
из кэша (иначе читатель успевает закэшировать старое значение).

---

## Чек-лист «хочу добавить интеграцию»

1. Это **сценарий** (что должен сделать продукт)? → папка в
   `Application/Features/...`.
2. Это **внешняя система**? → порт в `Application/Abstractions/<Направление>/`.
3. Это **конкретная технология**? → реализация в `Infrastructure/<Направление>/`
   + строка в `Infrastructure/DependencyInjection.cs`.
4. Это **транспорт** (WebSocket, cron, шина)? → Api/host, но логика всё равно
   остаётся в Application.
5. Нужен **новый NuGet**? → только в Infrastructure/Api и только после
   согласования; в Domain/Application — никогда.
