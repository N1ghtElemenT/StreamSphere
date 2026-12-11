# Жизненный цикл запроса: от HTTP до БД и обратно

Файл отвечает на вопрос: **«что именно происходит с одним запросом в
StreamSphere?»** Разобраны три показательных сценария, порядок middleware и
путь ошибок. Код-контрапункты лежат рядом — открывайте их вместе с текстом.

---

## 0. Общая схема любого запроса

```
Клиент (браузер/Postman)
   │  HTTP-запрос
   ▼
┌─────────────────── StreamSphere.Api ───────────────────┐
│ 1. CorrelationIdMiddleware   — ID запроса              │
│ 2. HttpLogging               — запись о запросе        │
│ 3. CORS / AuthN / AuthZ / RateLimit                    │
│ 4. Controller                 — HTTP -> Command/Query  │
│ 5. ResultExtensions           — Result -> HTTP-статус  │
│ 6. GlobalExceptionHandler     — исключения -> Problem  │
└───────────────────────────────┬────────────────────────┘
                                │ вызов Handler напрямую (DI)
                                ▼
┌─────────────── StreamSphere.Application ───────────────┐
│ Handler: валидация -> порты -> доменные методы -> UoW  │
│ Порты: IVideoRepository, IVideoStorage, ICurrentUser…  │
└───────────────────────────────┬────────────────────────┘
                                │ интерфейсы (направлены внутрь)
                                ▼
┌────────────── StreamSphere.Infrastructure ─────────────┐
│ Репозитории / Read-запросы / хранилище / кэш / SMTP    │
│ AppDbContext (EF Core) — физическая запись             │
└───────────────────────────────┬────────────────────────┘
                                │
                                ▼
                     PostgreSQL / S3 / Redis / ...
```

Три правила, которые держат всю схему:

1. **Зависимости смотрят внутрь.** Api знает про Application и Infrastructure,
   Application — только про Domain, Infrastructure — про Application+Domain
   (реализует их интерфейсы), Domain — ни про кого.
2. **Handler не знает про HTTP.** Он возвращает `Result`/кидает исключения.
   Коды ответа назначает только Api.
3. **Сущность не знает про технологии.** `Video.Publish()` не умеет ни в SQL,
   ни в JSON — только в предметную область.

---

## A. PublishVideo — запись с бизнес-правилом

Файлы:
`Api/Controllers/VideosController.cs` →
`Application/Features/Videos/Commands/PublishVideo/` →
`Domain/Videos/Video.cs` →
`Infrastructure/Persistence/Repositories/VideoRepository.cs` →
`Api/Extensions/ResultExtensions.cs`

| # | Где | Что происходит | Ответ при проблеме |
|---|---|---|---|
| 1 | Api, `Publish` | `new PublishVideoCommand(id)` из route-параметра | — |
| 2 | Api, `ResultExtensions` | — (ждёт результат) | — |
| 3 | Application, `PublishVideoHandler` | `ICurrentUser.UserId` — кто отправил запрос | `Unauthorized` → **401** |
| 4 | Application | `IVideoRepository.GetByIdAsync` — сущность для изменения | `NotFound` → **404** |
| 5 | Application | `IChannelRepository.GetByIdAsync(video.ChannelId)` + сравнение `OwnerId` с текущим пользователем | `Forbidden` → **403** |
| 6 | Domain, `Video.Publish()` | Проверка `Status == ReadyForPublication`, иначе `DomainRuleException` | исключение → **409** |
| 7 | Application | `IUnitOfWork.SaveChangesAsync()` — одна транзакция | сбой БД → **500** |
| 8 | Application | `Result.Success()` | — |
| 9 | Api, `ResultExtensions` | `NoContent()` | **204** |

Почему шаги 3–5 идут **до** шага 6: дешёвые проверки (идентичность, наличие,
права) — раньше дорогих и «шумных» (доменное правило, которое бросает
исключение). Порядок в Handler — это порядок отказов от дешёвых к дорогим.

Почему владелец канала проверяется в Handler, а не в `Video.Publish()`:
правило требует **второго агрегата** (`Channel`). Domain-сущность не может
загружать чужие данные — иначе она начала бы зависеть от БД. Ресурсная
авторизация («свой ли ресурс») — задача оркестрации, то есть Application.

---

## B. GetVideoById — путь чтения

Файлы:
`Api/Controllers/VideosController.cs` →
`Application/Features/Videos/Queries/GetVideoById/` →
`Application/Abstractions/Persistence/IVideoReadQueries.cs` →
`Infrastructure/Persistence/Queries/VideoReadQueries.cs`

| # | Где | Что происходит |
|---|---|---|
| 1 | Api | `new GetVideoByIdQuery(id)` |
| 2 | Application | Делегирование в `IVideoReadQueries.GetVideoDetailsAsync` |
| 3 | Infrastructure | LINQ: `AsNoTracking()`, `Where(Id)`, `Select(... => new VideoDetailsResponse(...))`, `SingleOrDefaultAsync` |
| 4 | Application | `null` → `Result.NotFound()`, иначе `Result.Success(details)` |
| 5 | Api | `Ok(value)` → **200** или `NotFound` → **404** |

Ключевые отличия от записи:

- **Сущность не создаётся.** Проекция сразу в DTO: меньше памяти, нет
  change tracking, нет риска «случайно сохранить» прочитанное.
- **`AsNoTracking`** — EF Core не следит за изменениями объекта.
- **Пагинация считается в SQL** (`COUNT` + `LIMIT/OFFSET`), а не в памяти
  приложения: 100 000 строк не грузятся, чтобы отдать 20.
- **Отдельный порт** `IVideoReadQueries` вместо `IVideoRepository`:
  у чтения и записи разные потребности, и путать их нельзя.

Кэширование вставляется ровно здесь: перед обращением к БД —
`ICacheService.GetAsync("video:details:{id}")`, при промахе — запрос и
`SetAsync`. Сценарий при этом не меняется, потому что кэш — тоже порт.

---

## C. UploadVideo — файл + метаданные

Файлы:
`Api/Contracts/Videos/UploadVideoRequest.cs` →
`Api/Controllers/VideosController.Upload` →
`Application/Features/Videos/Commands/UploadVideo/` →
`Infrastructure/Storage/LocalFileStorage.cs` (или `S3FileStorage`) →
`Domain/Videos/Video.cs` → `Infrastructure/Persistence/`

| # | Где | Что происходит | Ответ при проблеме |
|---|---|---|---|
| 1 | Api | `[FromForm] UploadVideoRequest` → `request.File.OpenReadStream()` → `UploadVideoCommand(Stream, FileName, ...)` | некорректная форма → 400 (model binding) |
| 2 | Api | `[RequestSizeLimit(500 MB)]` — потолок на уровне транспорта | **413** |
| 3 | Application | `UploadVideoValidator`: обязательные поля, белый список расширений (`.mp4/.webm/.mov/.mkv`) | `ValidationException` → **400** |
| 4 | Application | `ICurrentUser.UserId` | → **401** |
| 5 | Application | Владелец канала? | → **403** / **404** |
| 6 | Infrastructure | `IVideoStorage.SaveAsync(stream, fileName)` → возвращает `storageKey` | сбой хранилища → **500** |
| 7 | Domain | `Video.Create(..., VideoTitle.Create(title), ...)` — нормализация заголовка, статус `Draft`, видимость `Private` | `DomainRuleException` → **409** |
| 8 | Application | `IVideoRepository.AddAsync` + `IUnitOfWork.SaveChangesAsync` | сбой БД → **500**, файл удаляется компенсацией |
| 9 | Api | `CreatedAtAction(...)` → **201** + `Location: /api/videos/{id}` | — |

Почему бинарник и метаданные разведены:

| Где что | Почему |
|---|---|
| Файл — в S3/MinIO/на диске | Большие объекты дешевле отдавать напрямую (CDN/presigned URL), минуя приложение; бэкапятся и масштабируются отдельно от БД |
| Метаданные + `storageKey` — в PostgreSQL | Транзакционность, индексы, JOIN с каналом/комментариями; строка на видео — байты, не гигабайты |
| `IFormFile` — только в Api | Тип из `Microsoft.AspNetCore.Http`. Если он протечёт в Application, сценарий станет невызываемым из очереди/консоли |
| `Stream` — в команде | Универсальный поток: подходит и HTTP, и S3-загрузка, и чтение из файла в фоновой задаче |

Почему нужна компенсация (try/catch в Handler'е): файловое хранилище не
участвует в транзакции БД. Если `SaveChanges` упал после записи файла —
файл-сирота навсегда остался бы в бакете. Паттерн: запись во внешнюю
систему + откат вручную при ошибке дальнейших шагов.

---

## Порядок middleware и что делает каждый

Подробности и обоснование порядка — в `Program.cs` и
[`middleware-and-security.md`](middleware-and-security.md).

| # | Компонент | Тип | Что делает |
|---|---|---|---|
| 1 | `UseExceptionHandler` | встроенный | Ловит исключения всех последующих компонентов → ProblemDetails |
| 2 | `CorrelationIdMiddleware` | **свой** | Присваивает/принимает `X-Correlation-ID`, пишет в `TraceIdentifier`, возвращает заголовком |
| 3 | `UseHttpLogging` | встроенный | Логирует метод, путь, статус, длительность |
| 4 | `UseCors` | встроенный | Разрешённые origins; обрабатывает preflight `OPTIONS` |
| 5 | `UseAuthentication` | встроенный | Строит `HttpContext.User` из токена (после подключения JWT-схемы) |
| 6 | `UseAuthorization` | встроенный | Применяет `[Authorize]`/политики |
| 7 | `UseRateLimiter` | встроенный | Фиксированное окно на IP; **429** при исчерпании |
| 8 | `MapControllers` / `MapHub` | встроенный | Эндпоинты и SignalR |

Свой middleware = `Api/Middleware/` + `app.UseMiddleware<T>()`. Всё остальное —
штатные средства ASP.NET Core, свои колёса не изобретаются.

---

## Путь ошибки: Result vs исключения

```
                    ┌── Handler возвращает Result ──────────────┐
                    │  Unauthorized / Forbidden / NotFound /    │
                    │  Conflict / Failure                       │
                    ▼                                           │
          ResultExtensions.ToHttpResult                         │
                    │  401 / 403 / 404 / 409 / 400 / 204 / 200 │
                    ▼                                           │
              HTTP-ответ (ProblemDetails при отказе)            │
                                                                │
                    ┌── Handler кидает исключение ──────────────┤
                    │  ValidationException   ──► 400 + errors[]  │
                    │  DomainRuleException   ──► 409             │
                    │  всё прочее            ──► 500 + traceId   │
                    ▼                                           │
          GlobalExceptionHandler (в Api, единое место)           │
                    │                                           │
                    ▼                                           │
              HTTP-ответ (ProblemDetails)                       │
```

Полная таблица соответствия — в `ARCHITECTURE_README.md` (раздел
«Обработка ошибок») и в комментарии `Api/Extensions/ResultExtensions.cs`.

Чего в сценариях **нет по определению**:

- `return 404` / `StatusCode(403)` в Handler'ах — HTTP протёк в Application;
- `try/catch` вокруг `video.Publish()` ради кода ответа — правило и так
  превращается в 409 централизованно;
- `Result` для «непредвиденных» ошибок — для них есть исключения и 500.

---

## Чек-лист самопроверки

- [ ] Вызов `GET /api/videos/{id}` не создаёт сущность `Video` в памяти?
- [ ] В `PublishVideoHandler` нет ни одного упоминания HTTP-статуса?
- [ ] В `Video.Publish()` нет упоминания `DbContext`/`HttpRequest`?
- [ ] Отказ «нет прав» — 403, а не 404? «Не вошли» — 401, а не 403?
- [ ] Ошибка валидации возвращает список ошибок, а не одно строковое сообщение?
- [ ] Запрос с `X-Correlation-ID` возвращается тем же значением в ответе?
