# Стратегия тестирования

В Clean Architecture каждый уровень проверяется **своим способом** — именно
ради этого границы и проводятся. Ниже: что тестируется на каждом уровне, как
выглядят шаблоны тестов и почему нельзя перепутать уровни.

> Пакеты тестирования (xunit, FluentAssertions, WebApplicationFactory и т.д.)
> в проект **не устанавливаются** — условиями задачи. Всё ниже — шаблоны в
> Markdown: их можно скопировать в отдельный test-проект при реальной работе.

Структура test-проектов, которая обычно появляется рядом:

```
tests/
├── StreamSphere.Domain.Tests/          unit-тесты правил предметной области
├── StreamSphere.Application.Tests/     unit-тесты Handler'ов (fake-порты)
├── StreamSphere.Infrastructure.Tests/  интеграционные тесты БД/хранилищ
└── StreamSphere.Api.Tests/             интеграционные тесты HTTP (WebApplicationFactory)
```

Ссылки в csproj идут по тому же принципу, что и в src:
`Application.Tests → Application + Domain`, `Api.Tests → Api (+ всё)`.
Тестовый проект **не** попадает в production-сборку.

---

## 1. Domain Unit Tests — «правило ли работает?»

**Что проверяем:** инварианты сущностей, Value Objects, доменные события.
**Чего НЕ нужно:** БД, HTTP, DI-контейнер, моки — вообще ничего, кроме `new`.

Предмет Domain самый дешёвый в тестировании: один тест = десятки строк
производительности всех остальных уровней.

```csharp
// StreamSphere.Domain.Tests/VideoTests.cs  (ШАБЛОН — xunit)
public class VideoTests
{
    [Fact]
    public void Publish_WhenVideoNotReady_ThrowsDomainRule()
    {
        var video = Video.Create(
            channelId: Guid.NewGuid(),
            title: VideoTitle.Create("Тест"),
            description: null,
            storageKey: "videos/1.mp4",
            duration: TimeSpan.FromMinutes(1));

        // статус Draft -> публиковать нельзя
        Assert.Throws<DomainRuleException>(() => video.Publish());
        Assert.Equal(VideoStatus.Draft, video.Status);
    }

    [Fact]
    public void Publish_WhenReady_SetsStatusPublished()
    {
        var video = CreateReadyVideo();   // StartProcessing -> MarkAsReady...
        video.Publish();
        Assert.Equal(VideoStatus.Published, video.Status);
    }

    [Fact]
    public void Create_WithEmptyTitle_Throws() =>
        Assert.Throws<DomainRuleException>(() =>
            Video.Create(Guid.NewGuid(), VideoTitle.Create("   "),
                null, "k", TimeSpan.Zero));
}

public class PlaylistTests
{
    [Fact]
    public void AddVideo_SameVideoTwice_Throws()
    {
        var playlist = Playlist.Create(Guid.NewGuid(), "Мой", null);
        var videoId = Guid.NewGuid();

        playlist.AddVideo(videoId);

        Assert.Throws<DomainRuleException>(() => playlist.AddVideo(videoId));
        Assert.Single(playlist.Items);
    }
}

public class VideoTitleTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_Invalid_Throws(string? value) =>
        Assert.Throws<DomainRuleException>(() => VideoTitle.Create(value));

    [Fact]
    public void Create_TooLong_Throws()
    {
        var tooLong = new string('а', VideoTitle.MaxLength + 1);
        Assert.Throws<DomainRuleException>(() => VideoTitle.Create(tooLong));
    }
}
```

Что важно:

- тесты формулируются **на языке продукта** (`Publish_WhenVideoNotReady_Throws`),
  а не на языке методов;
- проверяются и **успех**, и **отказ** — правило, которое ничего не запрещает,
  не проверено;
- `Comment.Edit` чужого автора, `Channel.RemoveSubscriber` в минус,
  `User.ChangeRole` без прав модератора — кандидаты в те же таблицы.

---

## 2. Application Handler Unit Tests — «сценарий правильно оркестрирует?»

**Что проверяем:** последовательность шагов Handler'а, ветвления по отказам,
что вызваны нужные порты и **не** вызваны лишние.
**Как:** fake-реализации портов в конструктор — никакой БД и веб-хоста.

Порт в Application = шов, за который подставляется тестовая реализация:

```csharp
// StreamSphere.Application.Tests/Fakes/FakeVideoRepository.cs  (ШАБЛОН)
internal sealed class FakeVideoRepository : IVideoRepository
{
    public Video? VideoToReturn;
    public int AddCalls;

    public Task<Video?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(VideoToReturn);

    public Task AddAsync(Video video, CancellationToken ct = default)
    {
        AddCalls++;
        return Task.CompletedTask;
    }

    public Task<PagedResult<Video>> SearchAsync(string? s, int p, int ps, CancellationToken ct = default)
        => Task.FromResult(new PagedResult<Video>(Array.Empty<Video>(), p, ps, 0));
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
    public bool IsAuthenticated => UserId is not null;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCalls;
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveCalls++;
        return Task.FromResult(1);
    }
}
```

```csharp
// StreamSphere.Application.Tests/PublishVideoHandlerTests.cs  (ШАБЛОН)
public class PublishVideoHandlerTests
{
    [Fact]
    public async Task Handle_WhenNotAuthenticated_ReturnsUnauthorized()
    {
        var handler = new PublishVideoHandler(
            new FakeVideoRepository(),
            new FakeChannelRepository(),
            new FakeCurrentUser { UserId = null },   // не вошли
            new FakeUnitOfWork());

        var result = await handler.Handle(new PublishVideoCommand(Guid.NewGuid()), default);

        Assert.Equal(ResultStatus.Unauthorized, result.Status);   // -> 401
    }

    [Fact]
    public async Task Handle_WhenNotOwner_ReturnsForbidden_AndDoesNotSave()
    {
        var video = CreateVideoWithChannel();
        var videos = new FakeVideoRepository { VideoToReturn = video };
        var unitOfWork = new FakeUnitOfWork();

        var handler = new PublishVideoHandler(
            videos,
            new FakeChannelRepository { OwnerId = Guid.NewGuid() },  // чужой канал
            new FakeCurrentUser { UserId = Guid.NewGuid() },
            unitOfWork);

        var result = await handler.Handle(new PublishVideoCommand(video.Id), default);

        Assert.Equal(ResultStatus.Forbidden, result.Status);        // -> 403
        Assert.Equal(0, unitOfWork.SaveCalls);                     // НЕ сохраняли
    }

    [Fact]
    public async Task Handle_WhenReady_SavesOnce()
    {
        // arrange: видео в статусе ReadyForPublication, текущий пользователь — владелец
        // act:     await handler.Handle(...)
        // assert:  Success + SaveCalls == 1
    }
}
```

Почему это работает без базы: Handler зависитует только от интерфейсов, а
`DomainRuleException` бросает сама сущность — настоящая, не замоканная.

**Правила уровня:**

- фейки пишутся руками, мок-библиотеки необязательны (и почти не нужны —
  портов мало, методы тривиальны);
- тестировать нужно **важные ветвления**: 401/403/404/409/успех;
- нельзя проверять «как устроен SQL» — это уровень Infrastructure;
- валидаторы тестируются отдельно: `UploadVideoValidator.Validate` с
  таблицами допустимых/недопустимых входов (без Handler'а вообще).

---

## 3. Infrastructure Integration Tests — «запросы работают по-настоящему?»

**Что проверяем:** репозитории, read-запросы, конфигурации EF Core,
миграции, file storage.
**Как:** настоящая (или приближенная) БД.

```csharp
// StreamSphere.Infrastructure.Tests/VideoRepositoryTests.cs  (ШАБЛОН)
public class VideoRepositoryTests : IAsyncLifetime   // xunit + Testcontainers
{
    private PostgreSqlContainer _db = null!;
    private AppDbContext _context = null!;

    public async Task InitializeAsync()
    {
        _db = new PostgreSqlBuilder().Build();          // поднимает PostgreSQL в Docker
        await _db.StartAsync();
        _context = CreateContext(_db.GetConnectionString());
        await _context.Database.EnsureCreatedAsync();   // или MigrateAsync()
    }

    [Fact]
    public async Task GetById_ExistingVideo_ReturnsEntity()
    {
        var repo = new VideoRepository(_context);
        var expected = CreateVideo();
        await repo.AddAsync(expected);
        await _context.SaveChangesAsync();

        var actual = await repo.GetByIdAsync(expected.Id);

        Assert.NotNull(actual);
        Assert.Equal(expected.Title.Value, actual!.Title.Value);
    }

    [Fact]
    public async Task Search_WithTerm_FiltersInDatabase()
    {
        // Arrange: 3 видео с разными заголовками
        // Act:     repo.SearchAsync("cat", page: 1, size: 20)
        // Assert:  только совпавшее; TotalCount корректен (COUNT в SQL)
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();
}
```

Что здесь ловится и не ловится unit-тестами:

- неверный `HasConversion` для Value Object;
- отсутствующий индекс/JOIN (N+1);
- неправильная пагинация (смещение, границы страниц);
- поведение `AsNoTracking` и трекинга сущностей;
- нарушение FK/уникальных ограничений.

Без Docker для памятных сценариев допустим InMemory-провайдер EF Core — но
он **не** воспроизводит SQL-семантику, поэтому для запросов с `ILike`,
`Skip/Take` и проекциями честнее PostgreSQL.

---

## 4. Api Integration Tests — «HTTP-контракт соблюдается?»

**Что проверяем:** пайплайн целиком: middleware, model binding, статусы,
ProblemDetails, CORS, rate limiting, авторизацию.
**Как:** `WebApplicationFactory<Program>` — поднимает настоящее приложение
с подменёнными внешними зависимостями.

```csharp
// StreamSphere.Api.Tests/VideosEndpointTests.cs  (ШАБЛОН)
public class VideosEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public VideosEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            // Подменяем реализации портов: тестам не нужна реальная БД/S3.
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IVideoReadQueries>();
                services.AddScoped<IVideoReadQueries, FakeVideoReadQueries>();
                // ... аналогично IVideoStorage, IUnitOfWork
            });
        }).CreateClient();
    }

    [Fact]
    public async Task GetById_ExistingVideo_Returns200WithJson()
    {
        var response = await _client.GetAsync($"/api/videos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<VideoDetailsResponse>();
        Assert.NotNull(body!.Id);
    }

    [Fact]
    public async Task GetById_UnknownVideo_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"/api/videos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json",
            response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Publish_WithoutAuth_Returns401()
    {
        var response = await _client.PostAsync($"/api/videos/{Guid.NewGuid()}/publish", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_RejectsDisallowedFileType()
    {
        // multipart с файлом .exe -> 400 + errors[] в ProblemDetails
    }

    [Fact]
    public async Task CorrelationId_IsEchoedInResponse()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/videos");
        request.Headers.Add("X-Correlation-ID", "test-123");

        var response = await _client.SendAsync(request);

        Assert.Equal("test-123", response.Headers.GetValues("X-Correlation-ID").Single());
    }
}
```

Что ловится только здесь:

- порядок middleware (например, CORS-запрос без токена всё ещё проходит);
- корректность `ResultExtensions`/`GlobalExceptionHandler` (400/404/409/500);
- формат ProblemDetails и `traceId`;
- ограничение размера загрузки, rate limiting (429);
- что `IFormFile` не течёт в Application (компиляция — уже гарантия,
  а здесь — поведение).

---

## Как выбрать уровень — краткое правило

| Если вы пишете... | Тестируйте в... |
|---|---|
| `if` внутри сущности / Value Object | Domain unit |
| Шаг Handler'а, ветвление отказа, вызов порта | Application unit (fake-порты) |
| LINQ-запрос, конфигурацию EF, миграцию | Infrastructure integration |
| Middleware, контроллер, статус ответа, ProblemDetails | Api integration |

Три антипаттерна, которых стоит избегать:

1. **Тест сценария через реальную БД** — медленно, хрупко, не показывает
   ветвления. Ветвления — в unit-тестах Handler'а.
2. **Тест «сущности» через HTTP** — если правило не работает без сервера,
   правило ушло не в Domain.
3. **Мокать саму систему** — тест, который проверяет, что Handler вызвал
   метод заглушки, которой он же и пользуется, ничего не доказывает.
   Проверяйте **состояние и результат** (`ResultStatus`, `SaveCalls`),
   а не «что было вызвано вообще».
