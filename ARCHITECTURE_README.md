# StreamSphere — архитектурный справочник (Clean Architecture)

Обучающий backend-каркас условной видеоплатформы уровня YouTube на
**C# / ASP.NET Core (.NET 10)**. Проект — **подробный архитектурный образец**:
в нём показано, *где* живёт каждая часть приложения, *почему* именно там и
*как выглядит* реализация в настоящем коде. Часть сценариев реализована
полностью (три show-case ниже), часть — осмысленные заглушки с пошаговым
планом: цель — правильные границы логики, а не полноценный YouTube.

Руководство, по которому собрана структура: `CSharp_ASPNET_Core_Clean_Architecture_Guide.docx`.
Подробные практические разборы — в папке [`docs/`](docs/):

| Документ | О чём |
|---|---|
| [`docs/request-lifecycle.md`](docs/request-lifecycle.md) | Полный путь запроса: 3 show-case сценария, middleware-пайплайн, Result/Exception flow |
| [`docs/persistence-and-ef-core.md`](docs/persistence-and-ef-core.md) | AppDbContext, Unit of Work, репозитории vs read-запросы, конфигурации, миграции |
| [`docs/middleware-and-security.md`](docs/middleware-and-security.md) | Порядок middleware, аутентификация/авторизация, rate limiting, секреты, безопасность файлов |
| [`docs/testing-strategy.md`](docs/testing-strategy.md) | Четыре уровня тестирования и что тестируется на каждом |
| [`docs/optional-integrations.md`](docs/optional-integrations.md) | SignalR/чат, AI, фоновые задачи, почта, S3/MinIO, Redis |
| [`docs/where-to-put-new-code.md`](docs/where-to-put-new-code.md) | Чеклист «куда положить новый код» |

## Сборка и проверка

```bash
dotnet build StreamSphere.sln                      # 0 ошибок, 0 предупреждений
dotnet list src/StreamSphere.Api/StreamSphere.Api.csproj reference   # проверка ссылок
```

Сторонние NuGet-пакеты **не устанавливаются**: EF Core, JWT, FluentValidation,
AutoMapper, MediatR, Redis, S3-SDK — запрещены условиями задачи. Всё, что им
нужно, показано комментариями `МАКЕТ:`/`ПЛАН:` и примерами в Markdown.

## Четыре проекта и правило зависимостей

Зависимости направлены **внутрь**: внешний слой знает о внутреннем,
внутренний — никогда о внешнем.

```
StreamSphere.Api ─────────────► StreamSphere.Application ────► StreamSphere.Domain
        │                                ▲
        └───────────────► StreamSphere.Infrastructure ───────┘
                              (реализует порты Application)
```

| Проект | Назначение | Ссылки | Не должен содержать |
|---|---|---|---|
| **StreamSphere.Domain** | Сущности, бизнес-правила, Value Objects, enums, доменные события и исключения. Источник языка предметной области. | ни на что из остальных | EF Core, ASP.NET Core, HTTP, SQL, DTO |
| **StreamSphere.Application** | Сценарии (use cases): Commands/Queries, Handler'ы, валидаторы, порты к внешнему миру (`Abstractions`), общие модели (`Common`). | → Domain | ссылок на Infrastructure/Api, `HttpContext`, `DbContext`, `IFormFile` |
| **StreamSphere.Infrastructure** | Технические реализации портов: EF Core/PostgreSQL (`Persistence`), файловое хранилище (`Storage`), кэш (`Caching`), токены (`Identity`), почта, AI, очереди, DI-регистрация. | → Application, Domain | бизнес-правил и сценариев |
| **StreamSphere.Api** | HTTP/WS-адаптер: контроллеры, контракты, middleware, SignalR Hub, обработчик исключений, CORS/auth/rate limiting, `Program.cs` (composition root). | → Application, Infrastructure | бизнес-логики, SQL, работы с файлами |

Composition root: `StreamSphere.Api/Program.cs` вызывает
`AddApplication()` (Application/DependencyInjection.cs) и
`AddInfrastructure(configuration)` (Infrastructure/DependencyInjection.cs) —
знание о реализациях сосредоточено в одном месте.

**Что запрещено по проверке зависимостей:**
`Application` не ссылается на `Infrastructure`/`Api`; `Domain` не ссылается ни
на кого и не содержит `using Microsoft.*`/`using System.Data.*`.

## Структура каталогов и назначение

### StreamSphere.Domain

```
Domain/
├── Videos/            Video, VideoStatus, VideoVisibility,
│   └── Events/        VideoPublished (доменное событие)
├── Users/             User, UserRole
├── Channels/          Channel
├── Comments/          Comment
├── Playlists/         Playlist, PlaylistItem, Events/VideoAddedToPlaylist
├── Subscriptions/     Subscription
└── Shared/            Entity (базовый тип),
    ├── ValueObjects/  EmailAddress, VideoTitle
    └── DomainExceptions/ DomainRuleException
```

- Группировка **по предметным областям**, а не одна папка `Entities`.
- Инварианты инкапсулируются в сущностях: `Video.Publish()` бросает
  `DomainRuleException`, если видео не готово; `Playlist.AddVideo()` запрещает
  дубликат; `Comment.Edit()` запрещает правку чужого комментария.
- Value Objects (`EmailAddress`, `VideoTitle`) валидируют себя сами:
  «пустой заголовок» невозможно создать в принципе.
- Правило на **стыке двух агрегатов** («подписаться на свой канал») живёт в
  Handler'е Application, а не в Domain: сущность не знает чужих данных.
- Никаких ссылок на EF Core / ASP.NET Core.

### StreamSphere.Application

```
Application/
├── Abstractions/          Порты (интерфейсы) к внешнему миру — Application решает «что», Infrastructure — «как»
│   ├── Persistence/       IVideoRepository, IChannelRepository, IUserRepository,
│   │                      ICommentRepository, IPlaylistRepository, ISubscriptionRepository,
│   │                      IVideoReadQueries (read-path), IUnitOfWork
│   ├── Storage/           IVideoStorage (файлы/видео: Save/Delete)
│   ├── Identity/          ICurrentUser, ITokenService
│   ├── Caching/           ICacheService
│   ├── Email/             IEmailSender
│   ├── Ai/                IAiTextModerator (+ AiModerationResult)
│   ├── BackgroundJobs/    IBackgroundJobQueue
│   └── Chat/              IChatMessageStore (+ модель ChatMessage)
├── Common/                Действительно общее, без привязки к одной feature
│   ├── Results/           Result<T>, ResultStatus (ожидаемые отказы -> HTTP)
│   ├── Pagination/        PagedResult<T>
│   └── Exceptions/        ValidationException
├── Features/              Сценарии, сгруппированные по функциональности (CQRS-light)
│   ├── Videos/
│   │   ├── Commands/      UploadVideo/, PublishVideo/   (меняют состояние)
│   │   └── Queries/       GetVideoById/, SearchVideos/  (только читают)
│   ├── Users/             Commands/RegisterUser, Queries/GetUserById
│   ├── Channels/          Commands/CreateChannel, Queries/GetChannelById
│   ├── Comments/          Commands/AddComment, Queries/GetVideoComments
│   ├── Playlists/         Commands/CreatePlaylist, AddVideoToPlaylist, Queries/GetPlaylistById
│   ├── Subscriptions/     Commands/SubscribeToChannel, UnsubscribeFromChannel,
│   │                      Queries/GetSubscriptionStatus
│   └── Chat/              Commands/SendMessage, Queries/GetRecentMessages (для SignalR-хаба)
└── DependencyInjection.cs AddApplication(): регистрация Handler'ов и Validator'ов
```

**Каждая операция — отдельная папка** со своими файлами (там, где нужны):

| Файл | Когда создаётся | Пример |
|---|---|---|
| `XxxCommand.cs` / `XxxQuery.cs` | всегда | `PublishVideoCommand` |
| `XxxHandler.cs` | всегда — обычный класс, вызывается через DI напрямую | `PublishVideoHandler` |
| `XxxValidator.cs` | если у входа несколько нетривиальных правил | `UploadVideoValidator` |
| `XxxResult.cs` / `XxxResponse.cs` | если сценарий возвращает данные | `UploadVideoResult` |

Принципы:

- **CQRS без MediatR**: разделение Commands/Queries — организация кода,
  Handler регистрируется в DI (`services.AddScoped<...>()`) и вызывается
  контроллером напрямую. Никаких шин, диспетчеров и `ISender`.
- **Интерфейс только на настоящей границе**: порты (`Abstractions`) — там,
  где внешняя заменяемая зависимость (БД, хранилище, токены, почта, AI).
  У Handler'ов и Validator'ов интерфейсов нет.
- **Common — только общее**: `Result`, `PagedResult`, `ValidationException`.
  Папок `Helpers`, `Services`, `DTOs`-свалок нет; модель конкретного
  сценария лежит рядом с ним.
- Read-path отделён от записи: `IVideoReadQueries` возвращает готовые
  Response-модели (проекция выполняется в Infrastructure).

### StreamSphere.Infrastructure

```
Infrastructure/
├── Persistence/
│   ├── AppDbContext.cs            Сессия работы с БД; реализует IUnitOfWork
│   ├── Configurations/            VideoConfiguration, CommentConfiguration (mapping на таблицы)
│   ├── Migrations/                будущие миграции EF Core (dotnet ef migrations add)
│   ├── Repositories/              VideoRepository, ChannelRepository, ... — реализации портов (write-path)
│   └── Queries/                   VideoReadQueries — read-path с проекцией в DTO
├── Storage/                       LocalFileStorage (dev), S3FileStorage (prod, МАКЕТ)
├── Caching/                       NullCacheService (no-op), RedisCacheService (МАКЕТ)
├── Identity/                      CurrentUser (claims HttpContext), TokenService (JWT, МАКЕТ)
├── Email/                         SmtpEmailSender (МАКЕТ)
├── Ai/                            StubAiTextModerator (заглушка AI-провайдера)
├── BackgroundJobs/                InMemoryBackgroundJobQueue (очередь задач)
├── Chat/                          InMemoryChatMessageStore (хранилище сообщений)
└── DependencyInjection.cs         AddInfrastructure(): регистрация реализаций портов
```

Здесь только **техника**: EF Core, PostgreSQL, файлы, кэш, токены, SMTP, AI API.
Бизнес-правил и сценариев в этом проекте нет.

### StreamSphere.Api

```
Api/
├── Program.cs                     Composition root + пайплайн middleware (порядок осознанный)
├── Controllers/                   Videos, Users, Channels, Comments, Playlists, Subscriptions
├── Contracts/                     HTTP-модели, ТОЛЬКО если они отличаются от моделей Application
│   ├── Videos/UploadVideoRequest           (multipart/form-data с IFormFile)
│   ├── Comments/AddCommentRequest          (текст; VideoId в route)
│   └── Playlists/AddVideoToPlaylistRequest (VideoId в теле; PlaylistId в route)
├── ExceptionHandlers/             GlobalExceptionHandler -> единый ProblemDetails
├── Hubs/                          ChatHub — SignalR-транспорт чата
├── Middleware/                    CorrelationIdMiddleware (собственный)
├── Extensions/                    ServiceCollectionExtensions (CORS/rate limiting/HttpLogging/
│                                  SignalR/auth), ResultExtensions (Result -> HTTP), ApiPolicyNames
└── appsettings.json               connection strings, CORS origins, Jwt (без секретов)
```

Контроллеры **тонкие**: сверстать Command/Query из HTTP-данных → вызвать
Handler → превести `Result` в HTTP-статус (`ResultExtensions`).
Бизнес-правил, SQL и файловой логики в контроллерах нет.

## Три show-case сценария (самое важное для изучения)

### A. PublishVideo — запись + доменное правило

```
HTTP POST /api/videos/{id}/publish
  -> VideosController.Publish             (Api: HTTP -> PublishVideoCommand)
  -> PublishVideoHandler.Handle           (Application: оркестрация сценария)
       1. ICurrentUser.UserId             порт идентичности      -> 401
       2. IVideoRepository.GetByIdAsync   порт записи (сущность) -> 404
       3. IChannelRepository + OwnerId    ресурсная авторизация  -> 403
       4. Video.Publish()                 Domain: правило статуса -> DomainRuleException (409)
       5. IUnitOfWork.SaveChangesAsync    порт -> AppDbContext (Infrastructure)
  <- Result                               (Success / Unauthorized / NotFound / Forbidden / Conflict)
  -> ResultExtensions.ToHttpResult        (Api: Result -> 204/401/403/404/409)
```

Файлы: `VideosController.Publish`, `Features/Videos/Commands/PublishVideo/`,
`Domain/Videos/Video.Publish()`, `Extensions/ResultExtensions.cs`.

### B. GetVideoById — отдельный путь чтения

```
HTTP GET /api/videos/{id}
  -> VideosController.GetById             (Api: HTTP -> GetVideoByIdQuery)
  -> GetVideoByIdHandler.Handle           (Application: только обращение к порту чтения)
       -> IVideoReadQueries               порт read-path (в Application/Abstractions)
            -> Infrastructure/Persistence/Queries/VideoReadQueries
                 LINQ-проекция в VideoDetailsResponse, AsNoTracking, без сущностей
       <- готовый Response или null
  <- Result<VideoDetailsResponse>         -> ResultExtensions -> 200 / 404
```

Цель: **не грузить сущность целиком**, когда нужны 8 полей из двух таблиц.
Проекция сразу в DTO — в Infrastructure, а не «где-нибудь в Handler'е».

### C. UploadVideo — файл уходит в хранилище, метаданные в БД

```
HTTP POST /api/videos (multipart/form-data)
  -> VideosController.Upload              (Api: IFormFile -> Stream, контракт UploadVideoRequest)
  -> UploadVideoHandler.Handle            (Application)
       1. UploadVideoValidator            входные данные (+ белый список расширений) -> 400
       2. ICurrentUser.UserId            идентичность                              -> 401
       3. IChannelRepository + OwnerId    владелец канала                           -> 403/404
       4. IVideoStorage.SaveAsync         бинарник -> хранилище, вернулся storageKey
       5. Video.Create + VideoTitle       доменные правила                          -> 409
       6. IVideoRepository.AddAsync       метаданные -> сессия БД
       7. IUnitOfWork.SaveChangesAsync     одна транзакция SQL
  <- Result<UploadVideoResult>            -> 201 + Location / 400/401/403/404/409
```

Почему так: в PostgreSQL остаётся **строка с `storageKey`**, сам файл — в
S3/MinIO/на диске. БД остаётся лёгкой, файлы отдаются CDN напрямую, смена
хранилища не трогает ни одну таблицу. `IFormFile` в Application/Domain не
попадает никогда — HTTP живёт только в Api.

## Обработка ошибок: Result и исключения

| Ситуация | Механизм | Где решается | HTTP |
|---|---|---|---|
| Успех без тела / с телом | `Result.Success()` | Handler | 204 / 200 |
| Создание ресурса | `Result<T>.Success(...)` | контроллер `CreatedAtAction` | 201 + `Location` |
| Нет аутентификации | `Result.Unauthorized()` / `[Authorize]` | Handler / middleware | 401 |
| Нет прав (вход есть) | `Result.Forbidden()` | Handler (ресурсная авторизация) | 403 |
| Ресурс не найден | `Result.NotFound()` | Handler | 404 |
| Конфликт состояния / бизнес-правило нарушено | `DomainRuleException` / `Result.Conflict()` | Domain / Handler | 409 |
| Невалидные входные данные | `ValidationException` (из Validator'а) | Handler | 400 + список ошибок |
| Лимит запросов исчерпан | встроенный Rate Limiter | middleware | 429 |
| Непредвиденная ошибка | любое другое исключение | `GlobalExceptionHandler` | 500 + `traceId`, без стек-трейса |

Правило: **Handler не знает про HTTP**. Он возвращает `Result` со статусом или
кидает исключение, а `ResultExtensions` и `GlobalExceptionHandler` в Api
превращают это в коды ответа. Поэтому сценарий переиспользуем из контроллера,
фоновой задачи и SignalR-хаба без изменений.

## HTTP-пайплайн (порядок в Program.cs)

| # | Компонент | Тип | Зачем именно здесь |
|---|---|---|---|
| 1 | `UseExceptionHandler` | встроенный | ПЕРВЫМ: ловит ошибки всех последующих компонентов |
| 2 | `UseMiddleware<CorrelationIdMiddleware>` | **свой** | Сквозной ID запроса — до логирования, чтобы попасть во все записи |
| 3 | `UseHttpLogging` | встроенный | Фиксирует запрос/ответ после корреляции |
| 4 | `UseCors` | встроенный | До auth: preflight OPTIONS должен проходить без токена |
| 5 | `UseAuthentication` | встроенный | Вычисляет `HttpContext.User` (claims) до авторизации |
| 6 | `UseAuthorization` | встроенный | Применяет `[Authorize]`/политики после появления идентичности |
| 7 | `UseRateLimiter` | встроенный | Лимиты до обработки эндпоинтом, 429 при исчерпании |
| 8 | `MapControllers` / `MapHub` | встроенный | Эндпоинты — конец пайплайна |

Свои middleware регистрируются через `app.UseMiddleware<T>()`, встроенные —
через `app.UseXxx()`. Свои пишутся только там, где штатного механизма нет.

## Правила размещения новых файлов

1. **Новый сценарий** (действие пользователя) → папка в
   `Application/Features/<Область>/Commands|Queries/<ИмяОперации>/`:
   Command/Query + Handler (+ Validator/Response при необходимости).
   Зарегистрировать Handler в `Application/DependencyInjection.cs`.
2. **Новое бизнес-правило или сущность** → `Domain/<Область>/`.
   Если правило нарушается — `DomainRuleException` из `Shared/DomainExceptions`.
   Правило на стыке нескольких агрегатов → Handler Application.
3. **Новая внешняя зависимость** (БД, S3, Redis, почта, AI, очередь) →
   интерфейс в `Application/Abstractions/<Направление>/`,
   реализация в `Infrastructure/<Направление>/`,
   регистрация в `Infrastructure/DependencyInjection.cs`.
4. **HTTP-контракт** → `Api/Contracts/<Ресурс>/` **только** если форма
   запроса/ответа отличается от модели Application (multipart, route params).
   Иначе используйте модель сценария напрямую.
5. **Общая модель** → `Application/Common/` только если она реально общая
   для нескольких Features. «Полезно было бы» — не повод.
6. **Контроллер** → тонкий: собрать запрос, вызвать Handler, вернуть ответ.
   Бизнес-логика, SQL, файлы — в другие слои.
7. **Обработка ошибок** → ожидаемые отказы — `Result`, нарушение правила —
   `DomainRuleException`, валидация — `ValidationException`;
   HTTP-статусы назначает Api, а не Handler.
8. **Middleware** → свой только в `Api/Middleware/`, если штатного аналога нет;
   всё, что есть в ASP.NET Core (CORS, auth, логирование, rate limiting,
   exception handling), использовать штатное.
9. **Новый NuGet-пакет** — только во внешнем слое (Infrastructure/Api)
   и только после согласования: в макете пакетов нет вообще.

Подробнее и с примерами — [`docs/where-to-put-new-code.md`](docs/where-to-put-new-code.md).

## Тестирование (кратко)

| Уровень | Что проверяем | Как | Примеры |
|---|---|---|---|
| Domain Unit Tests | Бизнес-правила сущностей | `new Video(...)`, вызов метода, ожидание `DomainRuleException` | `docs/testing-strategy.md` |
| Application Handler Unit Tests | Оркестрация сценария | Fake-реализации портов в конструкторе Handler'а, без БД | там же |
| Infrastructure Integration Tests | Репозитории, конфигурации EF | Настоящая БД (Testcontainers/InMemory) | там же |
| Api Integration Tests | Пайплайн, статусы, ProblemDetails | `WebApplicationFactory<Program>` | там же |

Тестовые NuGet-пакеты в проект **не устанавливаются** — шаблоны только в Markdown.

## Статус проекта

- Сборка проходит: `dotnet build StreamSphere.sln` (0 ошибок, 0 предупреждений).
- **Реализовано полностью**: три show-case сценария (`UploadVideo`,
  `PublishVideo`, `GetVideoById`), доменные правила всех сущностей,
  `CorrelationIdMiddleware`, HTTP-пайплайн с rate limiting и логированием,
  SignalR-хаб чата, in-memory хранилище сообщений, `NullCacheService`.
- **Осмысленные заглушки** (`NotImplementedException` + план в комментариях):
  Handler'ы остальных сценариев, EF Core-репозитории/read-запросы,
  `AppDbContext.SaveChanges`, файловое хранилище, JWT-токен, SMTP, AI,
  Redis, S3. Они компилируются и показывают место будущей реализации.
- Не установлены и не требуются NuGet-пакеты. Места их подключения помечены
  комментариями `МАКЕТ:`/`ПЛАН:` в `Infrastructure/DependencyInjection.cs`,
  `ServiceCollectionExtensions.cs`, `AppDbContext.cs` и других файлах.
