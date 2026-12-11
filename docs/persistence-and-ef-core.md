# Персистентность и EF Core: где что лежит и как подключить

Практический разбор слоя `Infrastructure/Persistence/`. Отвечает на вопросы:
зачем отдельные репозитории и read-запросы, как Application просит сохранить
изменения, что такое конфигурации и миграции, и что писать в каждом файле.

> В текущем макете пакеты EF Core **не установлены** (условия задачи).
> Всё, что нужно для подключения, показано комментариями `МАКЕТ:`/`ПЛАН:`
> в коде и примерами ниже. Код-заглушки компилируются и не выполняются.

---

## Карта файлов

```
Infrastructure/Persistence/
├── AppDbContext.cs          Сессия работы с БД + реализация IUnitOfWork
├── Configurations/
│   ├── VideoConfiguration.cs    Mapping Video -> таблица videos
│   └── CommentConfiguration.cs  Mapping Comment -> таблица comments
├── Migrations/
│   └── MigrationsInfo.cs        Пометка о месте будущих миграций
├── Repositories/                 WRITE-PATH (сущности для изменения)
│   ├── VideoRepository.cs        : IVideoRepository
│   ├── ChannelRepository.cs      : IChannelRepository
│   ├── UserRepository.cs         : IUserRepository
│   ├── CommentRepository.cs      : ICommentRepository
│   ├── PlaylistRepository.cs     : IPlaylistRepository
│   └── SubscriptionRepository.cs : ISubscriptionRepository
└── Queries/
    └── VideoReadQueries.cs       READ-PATH (проекции в DTO)
```

Соответствие порт → реализация регистрируется в
`Infrastructure/DependencyInjection.cs`:

```csharp
services.AddScoped<AppDbContext>();
services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
services.AddScoped<IVideoRepository, VideoRepository>();
services.AddScoped<IVideoReadQueries, VideoReadQueries>();
```

---

## AppDbContext и Unit of Work: как Application просит сохранить

**Задача Application:** «я изменил сущности — сохрани всё разом».
**Задача Infrastructure:** «превратить это в одну транзакцию SQL».

Application видит только порт:

```csharp
// Application/Abstractions/Persistence/IUnitOfWork.cs
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

А `AppDbContext` — единственная реализация: она же `DbContext`, одна на
HTTP-запрос (Scoped), поэтому все репозитории одного запроса делят одну
сессию и одну транзакцию.

```csharp
// Как это выглядит после подключения EF Core (см. AppDbContext.cs):
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Video> Videos => Set<Video>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // Здесь же собираются доменные события сущностей (VideoPublished, ...)
    // — точка расширения перед фиксацией.
}
```

Почему Application не получает `DbSet<>` напрямую: тогда сценарии начнут
писать LINQ «как получится», и запросы разъедутся по всему проекту. Контроль
над запросами — в репозиториях/read-запросах, контроль над транзакцией — в
одном `IUnitOfWork`.

**Типичная оркестрация (из `UploadVideoHandler`):**

```csharp
await _videos.AddAsync(video, ct);        // сущность в сессии, SQL ещё нет
await _unitOfWork.SaveChangesAsync(ct);    // один SaveChanges -> одна транзакция
```

Несколько репозиториев в одном сценарии? Всё равно один `SaveChanges` —
изменения фиксируются атомарно, частичных «половин» не бывает.

---

## Write-path: репозитории

Репозиторий отвечает на вопрос **«достать/положить сущность, чтобы её
изменить»**. Методы минимальны и названы по задаче сценария, а не по CRUD:

```csharp
public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Video video, CancellationToken ct = default);
    Task<PagedResult<Video>> SearchAsync(string? term, int page, int size, CancellationToken ct = default);
}
```

Почему нет универсального `IRepository<T>` с `GetAll/Update/Delete`:

- он скрывает реальные запросы — через год никто не знает, что именно
  грузится (вся таблица? с навигациями?);
- он дублирует API EF Core, не добавляя ничего, кроме обёртки;
- сценарий получает методы, которыми не пользуется.

После подключения EF Core реализация выглядит так:

```csharp
internal sealed class VideoRepository(AppDbContext db) : IVideoRepository
{
    public async Task<Video?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await db.Videos.SingleOrDefaultAsync(v => v.Id == id, ct);

    public async Task AddAsync(Video video, CancellationToken ct) =>
        await db.Videos.AddAsync(video, ct);   // ещё не пишет в БД

    public async Task<PagedResult<Video>> SearchAsync(string? term, int page, int size, CancellationToken ct)
    {
        var query = db.Videos.AsNoTracking()
            .Where(v => v.Visibility == VideoVisibility.Public);

        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(v => EF.Functions.ILike(v.Title.Value, $"%{term}%"));

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(v => v.CreatedAtUtc)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        return new PagedResult<Video>(items, page, size, total);
    }
}
```

Здесь законно всё: `EF.Functions`, LINQ, `AsNoTracking` — цель слоя. Здесь
незаконно: `if (video.Status == ...) throw ...` — бизнес-правило убежало из
Domain.

---

## Read-path: `IVideoReadQueries` и проекция в DTO

Записи нужна **сущность** (change tracking + доменные методы). Чтению нужны
**пять полей из двух таблиц**. Это разные задачи — поэтому разные порты.

```csharp
// Application/Abstractions/Persistence/IVideoReadQueries.cs
public interface IVideoReadQueries
{
    Task<VideoDetailsResponse?> GetVideoDetailsAsync(Guid videoId, CancellationToken ct = default);
    Task<PagedResult<VideoListItem>> SearchAsync(string? term, int page, int size, CancellationToken ct = default);
}
```

Обратите внимание: порт возвращает **готовые Response-модели сценариев**, а
не сущности. Это безопасно намеренно — наружу не утекают навигационные
свойства и внутренние флаги.

Реализация — проекция прямо в SQL:

```csharp
internal sealed class VideoReadQueries(AppDbContext db) : IVideoReadQueries
{
    public async Task<VideoDetailsResponse?> GetVideoDetailsAsync(Guid id, CancellationToken ct) =>
        await db.Videos
            .AsNoTracking()                            // читаем и забываем
            .Where(v => v.Id == id)
            .Select(v => new VideoDetailsResponse(     // сущность НЕ создаётся
                v.Id, v.Title.Value, v.Description, v.ChannelId,
                v.Channel.Name,                        // join одним запросом
                v.Status.ToString(), v.ViewCount, v.CreatedAtUtc))
            .SingleOrDefaultAsync(ct);                 // null -> 404 в Handler'е
}
```

Что это даёт:

| Приём | Эффект |
|---|---|
| `Select` в DTO | В память попадают 8 полей, а не вся строка с навигациями |
| `AsNoTracking` | Нет накладных расходов на отслеживание изменений |
| `Count` + `Skip/Take` | Пагинация считается в SQL, не грузятся миллионы строк |
| JOIN в проекции | Один запрос вместо N+1 |

Read-path по определению **не изменяет данные** — это позволяет кэшировать
(`ICacheService`), читать из реплик и не бояться «случайного сохранения».

---

## Configurations: почему mapping живёт в Infrastructure

`VideoConfiguration` описывает детали конкретной БД: длины колонок, индексы,
поведение при удалении. Домен об этом знать не должен — иначе `Video` был бы
украшен атрибутами одной конкретной ORM.

```csharp
internal sealed class VideoConfiguration : IEntityTypeConfiguration<Video>
{
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        builder.HasKey(x => x.Id);

        // Value Object -> строка: конвертер описывает границу типа.
        builder.Property(x => x.Title)
               .HasConversion(t => t.Value, v => VideoTitle.Create(v))
               .HasMaxLength(VideoTitle.MaxLength)
               .IsRequired();

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);

        builder.HasIndex(x => new { x.ChannelId, x.CreatedAtUtc }); // лента канала
        builder.HasIndex(x => x.Status);                            // очередь модерации

        builder.HasOne<Channel>().WithMany()
               .HasForeignKey(x => x.ChannelId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
```

Конфигурации подключаются автоматически:
`modelBuilder.ApplyConfigurationsFromAssembly(...)` в `AppDbContext` — новые
файлы регистрировать руками не нужно.

Правило размещения: **длина колонки, индекс, FK — про БД** (Infrastructure);
**«что такое Video и когда его можно опубликовать»** — про Domain.

---

## Migrations: работа со схемой

Миграции — зафиксированные изменения схемы, которые генерирует инструмент, но
коммитит и ревьюит человек.

```bash
# после подключения пакетов Microsoft.EntityFrameworkCore.Design + Npgsql
dotnet ef migrations add InitialCreate --project src/StreamSphere.Infrastructure --startup-project src/StreamSphere.Api
dotnet ef database update --project src/StreamSphere.Infrastructure --startup-project src/StreamSphere.Api
```

Правила:

1. Миграция создаётся только после того, как код и конфигурации готовы.
2. Миграцию нельзя применить «не читая»: посмотрите сгенерированный SQL.
3. В production — отдельный шаг деплоя; откатывать миграцию сложнее, чем
   сделать правильно с первого раза.
4. `Migrations/` — часть Infrastructure: это деталь конкретной СУБД.

---

## Типовые ошибки

| Ошибка | Почему плохо | Правильно |
|---|---|---|
| LINQ в Handler'е (`db.Videos.Where...`) | Сценарий зависит от EF Core, тесты требуют БД | Порт в Application, запрос в Infrastructure |
| `SaveChanges` в репозитории «на всякий случай» | Полу-транзакции: часть записей уехала, часть нет | Фиксация только через `IUnitOfWork` в Handler'е |
| Готовить DTO в репозитории и называть это read-path | Смешение путей, трудно кэшировать | Отдельный `IVideoReadQueries` |
| `Include(...)` «на всякий случай» | Раздувает выборку, ломает пагинацию | Проекция только нужных полей |
| Бизнес-правило в `OnModelCreating`/конфигурации | Правило про БД, а не про предметную область | Domain-метод; конфигурация — только про схему |
| Секреты БД в `appsettings.json` | Утечка при попадании в Git | `ConnectionStrings__Main` из env / user secrets |

---

## Порядок подключения EF Core (план, пакеты не ставим)

1. `Infrastructure.csproj`: `PackageReference` на
   `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`,
   `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`.
2. `AddDbContext<AppDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Main")))`
   в `DependencyInjection.cs`.
3. `AppDbContext` наследует `DbContext`, добавляет `DbSet<>` и `OnModelCreating`.
4. `Configurations/*` реализуют `IEntityTypeConfiguration<T>`.
5. Репозитории и `VideoReadQueries` получают `AppDbContext` через конструктор
   (primary constructor) и пишут реальные запросы.
6. Первая миграция + `dotnet database update`.
7. Секреты подключения — из переменных окружения.

После этого **ни один Handler не меняется**: они уже зависят от портов.
