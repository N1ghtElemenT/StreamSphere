# Middleware и безопасность

Практический разбор HTTP-пайплайна StreamSphere: порядок middleware, граница
между своими и встроенным, аутентификация/авторизация, rate limiting, работа
с файлами и секреты. Код-контрапункты:
`src/StreamSphere.Api/Program.cs`, `Extensions/`, `Middleware/`,
`ExceptionHandlers/`.

---

## Порядок пайплайна и почему именно такой

```csharp
app.UseExceptionHandler();                     // 1
app.UseMiddleware<CorrelationIdMiddleware>();  // 2  (свой)
app.UseHttpLogging();                          // 3
app.UseCors(ApiPolicyNames.Frontend);          // 4
app.UseAuthentication();                       // 5
app.UseAuthorization();                        // 6
app.UseRateLimiter();                          // 7

app.MapControllers();                          // 8
app.MapHub<ChatHub>("/hubs/chat");             // 8
```

| # | Почему именно здесь |
|---|---|
| 1 `UseExceptionHandler` | **Первым.** Он должен поймать ошибки всех остальных компонентов, включая ошибки самих middleware. Поставили бы после — часть исключений ушла в штатный 500 без ProblemDetails |
| 2 Correlation ID | **До логирования**, чтобы идентификатор попал во все записи этого запроса |
| 3 `UseHttpLogging` | После корреляции (логи с ID), до обработки — фиксирует и успешные, и упавшие запросы |
| 4 `UseCors` | **До аутентификации:** preflight `OPTIONS` приходит без токена, иначе браузер не сможет делать POST/PUT |
| 5 `UseAuthentication` | Вычисляет `HttpContext.User` из токена; без него авторизация не знает, кто вы |
| 6 `UseAuthorization` | Применяет `[Authorize]`/политики — уже при наличии идентичности |
| 7 `UseRateLimiter` | **До эндпоинтов:** лимит экономит работу по обработке; после auth — чтобы (при необходимости) лимитировать по пользователю, а не только по IP |
| 8 `Map*` | Эндпоинты — конец пайплайна |

Помните: middleware выполняются и на **ответном** пути (сверху вниз на входе,
снизу вверх на выходе) — `UseHttpLogging` пишет статус уже после обработки.

---

## Свои и встроенные: как отличить

| | Свой middleware | Встроенный компонент |
|---|---|---|
| Где лежит | `Api/Middleware/` | ASP.NET Core (shared framework) |
| Регистрация | `app.UseMiddleware<T>()` | `app.UseXxx()` / `AddXxx()` |
| Пример в проекте | `CorrelationIdMiddleware` | exception handling, CORS, auth, логирование, rate limiting |
| Когда писать | Штатного аналога нет либо он не подходит | Всегда, когда есть штатный |

**Свои AuthenticationMiddleware/AuthorizationMiddleware НЕ пишутся** —
это `UseAuthentication`/`UseAuthorization`, они работают со схемами
аутентификации. Своя логика поверх — только если нужно то, чего не делает
ни один из них.

### Свой middleware: CorrelationId

```csharp
// Api/Middleware/CorrelationIdMiddleware.cs
public async Task InvokeAsync(HttpContext context)
{
    // принять X-Correlation-ID от клиента (с санитизацией) или сгенерировать;
    context.TraceIdentifier = correlationId;   // попадает в системные логи
    // вернуть заголовок в ответе;
    // BeginScope(...) — все записи запроса получают ID автоматически;
    await _next(context);
}
```

Зачем: один запрос = много логов (HTTP, EF, хранилище). Сквозной ID связывает
их в одну цепочку; тот же ID уходит клиенту в `traceId` ProblemDetails — по
нему можно найти причину 500 в логах.

---

## Аутентификация и авторизация

Три разных вопроса — три разных механизма. Путать их нельзя.

| Вопрос | Механизм | Где в проекте |
|---|---|---|
| **Кто вы?** (идентичность) | Аутентификация: токен -> claims -> `HttpContext.User` | `UseAuthentication` + (будущий) JWT-схема; порт `ICurrentUser` |
| **Вам ли это разрешено в принципе?** (роль) | Ролевая авторизация: `[Authorize(Roles = "...")]` / политики | `UseAuthorization` + `AddAuthorization` (политики описаны в `ServiceCollectionExtensions`) |
| **Это ваш ресурс?** (объект) | Ресурсная авторизация: сравнение владельца с текущим пользователем | **В Handler'е** через `ICurrentUser` |

### Текущее состояние в макете

Пакет `Microsoft.AspNetCore.Authentication.JwtBearer` не установлен, поэтому
схема аутентификации не подключена: `ICurrentUser.UserId` всегда `null`, и
сценарии честно отвечают `401 Unauthorized`. Место подключения помечено
комментарием в `ServiceCollectionExtensions.AddApiServices`.

### Ресурсная авторизация — реализована (посмотрите!)

`PublishVideoHandler` и `UploadVideoHandler`:

```csharp
var userId = _currentUser.UserId;
if (userId is null) return Result.Unauthorized(...);        // 401: не вошли

var channel = await _channels.GetByIdAsync(video.ChannelId, ct);
if (channel is null) return Result.NotFound(...);           // 404: нет объекта

if (channel.OwnerId != userId.Value)
    return Result.Forbidden(...);                           // 403: не ваш ресурс
```

Ключевые правила:

1. **ID пользователя берётся из `ICurrentUser` (claims токена), а не из тела
   запроса.** Клиент может прислать `UserId` другого человека; клейм подделать
   нельзя без валидной подписи. Принимать идентичность из payload —
   классическая уязвимость BOLA/IDOR.
2. **403 vs 404:** «нет прав» и «нет ресурса» — разные ответы. Прятать
   существование за 404 в этом проекте не принято: это сбивает клиента и не
   даёт реальной защиты (ID всё равно можно перебрать).
3. **Роль не является заменой владельцу:** модератор может удалять
   комментарии (правило в `Comment.Delete`), но публиковать чужое видео —
   нет. Роль проверяется политикой/атрибутом, владелец — в Handler'е.

### Ролевая авторизация (как будет выглядеть)

```csharp
// регистрация политики (ServiceCollectionExtensions):
options.AddPolicy("ModeratorOnly", p => p.RequireRole("Admin", "Moderator"));

// применение:
[Authorize(Policy = "ModeratorOnly")]
[HttpDelete("{id:guid}")]
public async Task<IActionResult> Remove(...)
```

Атрибуты не ставятся в текущем макете: без подключённой схемы аутентификации
они роняли бы запросы на рантайме. Описаны здесь и в комментариях DI.

---

## Логирование

- **HTTP-запросы** — встроенный `AddHttpLogging`/`UseHttpLogging`
  (метод, путь, статус, длительность). Заголовки с секретами
  (`Authorization`, `Cookie`) в лог по умолчанию не попадают — явно
  настраивайте `LoggingFields`, если расширяете.
- **Приложения** — `ILogger<T>` в Handler'ах/адаптерах (если нужно).
- **Ошибки** — `GlobalExceptionHandler` логирует 500 с полным исключением,
  а 400/409 — как предупреждение (это штатный отказ, не сбой).
- **Сквозной ID** — `CorrelationIdMiddleware` кладёт его в scope логирования.

Чего не логировать никогда: пароли, токены, ключи подписи, тела
аутентификации, содержимое файлов.

---

## Rate Limiting

Встроенный `UseRateLimiter` с двумя уровнями (см.
`ServiceCollectionExtensions`):

| Уровень | Лимит | Как включить |
|---|---|---|
| Глобальный (`GlobalLimiter`) | 100 запросов/мин на IP | Уже включён, действует на все эндпоинты |
| Именованная политика (`GlobalRateLimitPolicy`) | 5/мин на IP | `[EnableRateLimiting("global")]` на методе контроллера |

Ответ при исчерпании — **429 Too Many Requests** (настраивается через
`RejectionStatusCode`).

Когда политика уместна: тяжёлые/опасные эндпоинты — загрузка видео,
регистрация, отправка сообщений, попытки входа. Общий флуд эффективно
сдерживает глобальный лимит.

Свой rate limiter писать не нужно: `System.Threading.RateLimiting` входит в
shared framework.

---

## Безопасная обработка файлов

Сценарий `UploadVideo` — концентрат требований:

| Требование | Реализация |
|---|---|
| Ограничение размера | `[RequestSizeLimit(500_000_000)]` на контроллере (транспорт) + проверка в валидаторе (сценарий) |
| Тип файла | **Белый список** расширений в `UploadVideoValidator` (`.mp4/.webm/.mov/.mkv`), а не чёрный список запрещённых |
| Имя файла | Используется только для расширения; реальное имя объекта в хранилище — `Guid`, чтобы исключить path traversal и коллизии |
| Путь в хранилище | Ключ формируется сервером; при удалении — валидация «ключ внутри корня» (см. комментарии `LocalFileStorage.DeleteAsync`) |
| Где лежит файл | Вне БД: `StorageKey` в строке, бинарник в хранилище |
| HTTP-тип | `IFormFile` остаётся в `Api/Contracts` — в Application уходит `Stream` |
| Откат | Компенсирующее `IVideoStorage.DeleteAsync` при ошибке сохранения метаданных |

Никогда не принимать от клиента готовый путь/URL для записи — только поток
и имя, а ключ генерирует сервер.

---

## Секреты

| Что | Где хранится | Где НЕ хранится |
|---|---|---|
| Строка подключения с паролем | env (`ConnectionStrings__Main`), user secrets, secret store | Git, продакшен-`appsettings.json` |
| Ключ подписи JWT (`Jwt:Key`) | env / user secrets | вообще в репозитории (в `appsettings.json` его намеренно нет) |
| Ключи S3/AI/SMTP | env / secret store | репозиторий, логи, ответы API |
| Значения в `appsettings.json` | только несекретные настройки и dev-дефолты | — |

В репозитории лежит `appsettings.json` с локальными dev-значениями
(`postgres/postgres`) и комментарием-предупреждением; `appsettings.Development.json`
переопределяет логирование. Практика для production: `dotnet user-secrets`
при разработке, переменные окружения при деплое.

Дополнительно: в `.gitignore` должны быть `appsettings.*.Production.json`,
`*.pfx`, `.env` — и это стоит проверить до первого коммита.

---

## Единый формат ошибок

`GlobalExceptionHandler` отвечает всем одинаково:

```json
{
  "status": 409,
  "title": "Video is not ready for publication.",
  "instance": "/api/videos/3f2a.../publish",
  "traceId": "00-abc123..."
}
```

- `traceId` — ссылка на логи (корреляция);
- стек-трейс наружу не уходит;
- для 400 добавляется массив `errors` из `ValidationException`.

Полная таблица «ситуация → статус» — в `ARCHITECTURE_README.md`.

---

## Чек-лист безопасности

- [ ] Идентичность берётся из `ICurrentUser`, а не из тела запроса?
- [ ] «Не вошли» = 401, «не ваше» = 403, «нет такого» = 404?
- [ ] Файлы: белый список расширений, серверный ключ, лимит размера?
- [ ] Секретов в Git нет; `Jwt:Key` отсутствует в `appsettings.json`?
- [ ] Rate limiting включён, тяжёлые эндпоинты — под политикой?
- [ ] В логи не попадают пароли/токены/заголовки авторизации?
- [ ] 500 отдаёт `traceId`, но не стек-трейс?
- [ ] Свои middleware только там, где нет штатного аналога?
