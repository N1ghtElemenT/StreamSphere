# Куда положить новый код: чек-лист

Короткий рабочий документ: пришли с задачей — пройди по шагам и получишь
правильную папку. Каждый шаг сопровождается примером из StreamSphere.

---

## Шаг 0. Определи тип задачи

| Задача | Тип | Куда |
|---|---|---|
| «Видео нельзя публиковать, если оно не готово» | бизнес-правило | Domain |
| «Пользователь подписывается на канал» | сценарий (действие) | Application/Features |
| «Получить страницу каталога с фильтром» | сценарий чтения | Application/Features/.../Queries |
| «Файлы лежат в S3» | внешняя технология | Port → Application/Abstractions, реализация → Infrastructure |
| «Формат multipart отличается от команды» | HTTP-контракт | Api/Contracts |
| «Нужен сквозной ID у каждого запроса» | транспортная операция | Api/Middleware |
| «Общая для всех Features модель типа Result» | действительно общее | Application/Common |

---

## Шаг 1. Новое бизнес-правило или сущность → Domain

**Признак:** правило сформулировано на языке продукта и не требует БД/HTTP.

```
src/StreamSphere.Domain/<Область>/
   Сущность.cs            методы с проверками, DomainRuleException
   Enum.cs                статусы/роли/видимости
   ValueObjects/          самовалидируемые типы (VideoTitle, EmailAddress)
   Events/                доменные события (VideoPublished)
```

Примеры из проекта:

- `Video.Publish()` — нельзя опубликовать неготовое;
- `Playlist.AddVideo()` — нельзя добавить дубликат;
- `Comment.Edit()` — править может только автор;
- `Channel.RemoveSubscriber()` — счётчик не уйдёт в минус.

**Нельзя в Domain:** `using Microsoft.*`, `using System.Data.*`, `DbContext`,
`HttpRequest`, DTO для HTTP, строки SQL.

**Порог:** правило на стыке двух агрегатов («подписаться на свой канал»)
не вставляйте в сущность — оно уедет в Handler Application.

---

## Шаг 2. Новый сценарий → Application/Features

**Признак:** это действие, которое запускает пользователь (или система).

```
src/StreamSphere.Application/Features/<Область>/Commands|Queries/<ИмяОперации>/
   XxxCommand.cs  или  XxxQuery.cs     всегда — record с данными
   XxxHandler.cs                       всегда — обычный класс, метод Handle
   XxxValidator.cs                     если правил входа несколько
   XxxResult.cs / XxxResponse.cs       если сценарий возвращает данные
```

Дальше — **обязательная регистрация** в `Application/DependencyInjection.cs`:

```csharp
services.AddScoped<RenameChannelHandler>();
```

И вызов из контроллера:

```csharp
var result = await _renameChannel.Handle(command, cancellationToken);
return result.ToHttpResult(this);
```

### Правила Handler'а

| Можно | Нельзя |
|---|---|
| Зависеть от портов (`IVideoRepository`, `ICurrentUser`, ...) | `HttpContext`, `DbContext`, `IFormFile` |
| Вызывать доменные методы (`video.Publish()`) | Писать `if (status == Draft)` вместо вызова доменного метода |
| Возвращать `Result` / бросать `ValidationException` | Возвращать HTTP-статусы (`return 404`) |
| Ручной маппинг полей в Response | AutoMapper-профили на весь проект |
| `CancellationToken` в каждой сигнатуре | Интерфейс для самого Handler'а |

### Когда нужен Validator

- Несколько правил входа (обязательность, длина, формат, белые списки) →
  отдельный `XxxValidator` + `throw new ValidationException(errors)`.
- Одна проверка длины/пустоты → она уже есть в Domain (Value Object /
  фабрика сущности), дублировать не нужно.
- Проверка бизнес-допустимости («можно ли публиковать») → **не** валидатор,
  а Domain или Handler (с `Result.Conflict`).

---

## Шаг 3. Новая внешняя зависимость → порт + адаптер

**Признак:** нужен доступ к системе, которой нет в проекте (S3, Redis, SMTP,
чужой API, AI-провайдер, очередь).

```
1) Application/Abstractions/<Направление>/IXxx.cs     — интерфейс (+ свои модели)
2) Infrastructure/<Направление>/XxxAdapter.cs         — реализация
3) Infrastructure/DependencyInjection.cs              — строка регистрации
```

Примеры в проекте: `IVideoStorage`/`LocalFileStorage`+`S3FileStorage`,
`ICacheService`/`NullCacheService`+`RedisCacheService`, `IEmailSender`,
`IAiTextModerator`, `IBackgroundJobQueue`, `IChatMessageStore`.

Правила:

- порт называется **по задаче** (`IVideoStorage`), а не по технологии
  (`IS3Client`) и не по таблице (`IVideoCrud`);
- методы порта — ровно те, что нужны сценарию, не «на всякий случай»;
- NuGet пакеты — **только** в Infrastructure/Api.

---

## Шаг 4. Формат HTTP отличается → Api/Contracts

**Признак:** вход/выход HTTP нельзя выразить моделью сценария как есть.

| Ситуация | Нужен контракт? |
|---|---|
| JSON-тело совпадает с Command | Нет — используйте Command напрямую |
| multipart + `IFormFile` | Да (`UploadVideoRequest`) |
| ID в route, а не в теле | Иногда: если в Command он единственный полезный параметр — нет, контроллер соберёт сам |
| Ответ — вложенный JSON другой формы | Да |

Никогда не дублируйте «просто для порядка»: три одинаковые модели в трёх
слоях — это не чистая архитектура, а шум.

---

## Шаг 5. Транспортная операция → Api (или host)

- **Свой middleware** → `Api/Middleware/` + `app.UseMiddleware<T>()`.
  Сначала проверьте, нет ли штатного механизма (CORS, auth, логирование,
  rate limiting, exception handling — штатные).
- **SignalR Hub** → `Api/Hubs/`, логика — в Application.
- **Фоновое расписание** → host/Infrastructure, но сама задача — Handler
  в Application.

---

## Шаг 6. Общая модель → Application/Common (строго по делу)

`Common/` пополняется, только если модель используют **несколько** Features
одинаково. Исторически здесь `Result`, `PagedResult`, `ValidationException`.

Признаки «ложного Common»: модель используется одной фичей; название
начинается с `Common`/`Base`/`Helper`; в папке больше 5–6 файлов.
Такое — разбирать обратно в Features.

**Папок `Helpers/`, `Utils/`, `Services/`, `DTOs/` в проекте нет и не должно.**

---

## Шаг 7. Проверка после правок

```bash
dotnet build StreamSphere.sln
dotnet list src/StreamSphere.Api/StreamSphere.Api.csproj reference
```

Мысленный тест (5 вопросов):

1. Я написал `if (status == ...)` не в сущности? → правило убежало из Domain.
2. В Handler'е мелькнуло `HttpContext`/`IFormFile`/`StatusCode`? → протечка
   транспорта в сценарий.
3. В Domain появился `using Microsoft...`? → протечка технологии внутрь.
4. Я создал интерфейс для Handler'а/валидатора? → шум, удалите.
5. Я скопировал модель сценария в `Api/Contracts` без изменений? →
   используйте модель сценария напрямую.

---

## Быстрая таблица соответствия

| Новая сущность | `Domain/<Область>/Сущность.cs` |
|---|---|
| Новое правило существующей сущности | метод в этой сущности |
| Новый сценарий изменения | `Features/<Область>/Commands/<Операция>/` + DI |
| Новый сценарий чтения | `Features/<Область>/Queries/<Операция>/` + DI |
| Новая таблица/запрос EF | `Infrastructure/Persistence/Configurations|Repositories|Queries/` |
| Новая внешняя система | порт в `Abstractions/`, адаптер в `Infrastructure/` |
| Новый HTTP-формат | `Api/Contracts/<Ресурс>/` |
| Новый эндпоинт | метод контроллера (тонкий!) |
| Новый middleware | только если нет штатного |
| Новая политика авторизации | `ServiceCollectionExtensions` + `[Authorize]` |
| Общая модель | `Application/Common/` (только если действительно общая) |
