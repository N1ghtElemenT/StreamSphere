# StreamSphere

Обучающий backend условной видеоплатформы уровня YouTube на
**C# / ASP.NET Core (.NET 10) + PostgreSQL** — каркас модульного монолита
в духе Clean Architecture.

Подробная архитектура (что где живёт и почему):

- [`ARCHITECTURE_README.md`](ARCHITECTURE_README.md) — справочник по слоям, правилам зависимостей и show-case сценариям;
- [`ARCHITECTURE_EXPLAINED.md`](ARCHITECTURE_EXPLAINED.md) — объяснение архитектуры простыми словами;
- [`docs/`](docs/) — разборы: жизненный цикл запроса, персистентность и EF Core, middleware и безопасность, тестирование.

## Структура решений

```
StreamSphere.Api ─────────────► StreamSphere.Application ────► StreamSphere.Domain
        │                                ▲
        └───────────────► StreamSphere.Infrastructure ───────┘
                              (реализует порты Application)
```

| Проект | Назначение |
|---|---|
| `src/StreamSphere.Domain` | Сущности, бизнес-правила, Value Objects, доменные исключения. Без внешних зависимостей. |
| `src/StreamSphere.Application` | Сценарии (CQRS-light: Commands/Queries + Handler'ы), порты (`Abstractions`), общие модели (`Common`). |
| `src/StreamSphere.Infrastructure` | EF Core + PostgreSQL (`Persistence`), файловое хранилище (`Storage`), Identity, кэш, почта, DI-регистрация. |
| `src/StreamSphere.Api` | HTTP-адаптер: контроллеры, middleware, обработчик исключений, `Program.cs` (composition root). |

Зависимости направлены **внутрь**: внешний слой знает о внутреннем,
внутренний — никогда о внешнем.

## Быстрый старт

### 0. Требования

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0);
- Docker Desktop (или любой Docker с поддержкой compose v2);
- (опционально) `dotnet-ef` — tool для миграций (шаг 3).

### 1. Поднять базу данных

```bash
docker compose up -d
```

PostgreSQL 18 поднимется на `localhost:5432` с базой `streamsphere`
(пользователь/пароль `postgres/postgres` — dev-дефолты, см. `compose.yaml`).
Проверить готовность:

```bash
docker compose ps          # статус должен быть healthy
docker compose logs postgres
```

Свои значения (пароль, порт) можно переопределить через `.env`
(шаблон — `.env.example`; сам `.env` в Git не попадает).

Строка подключения уже настроена в
`src/StreamSphere.Api/appsettings.json`:

```
Host=localhost;Database=streamsphere;Username=postgres;Password=postgres
```

В production она переопределяется переменной окружения
`ConnectionStrings__Main` — секреты в репозиторий не кладутся.

### 2. Собрать решение

```bash
dotnet build StreamSphere.sln --configuration Release
```

Должно собраться без ошибок и предупреждений.

### 3. Применить миграции EF Core

Миграции фиксируют схему БД в коде (`src/StreamSphere.Infrastructure/Persistence/Migrations/`).

Если tool ещё не установлен:

```bash
dotnet tool install --global dotnet-ef
```

Создать миграцию (выполняется при изменении моделей/конфигураций):

```bash
dotnet ef migrations add InitialCreate ^
  --project src/StreamSphere.Infrastructure ^
  --startup-project src/StreamSphere.Api
```

Применить миграции к базе (БД из шага 1 должна быть запущена):

```bash
dotnet ef database update ^
  --project src/StreamSphere.Infrastructure ^
  --startup-project src/StreamSphere.Api
```

> На Linux/macOS используйте `\` вместо `^`.

### 4. Запустить API

```bash
dotnet run --project src/StreamSphere.Api
```

Проверить:

```bash
curl http://localhost:5000/health      # Healthy — процесс жив
```

Адрес берётся из `src/StreamSphere.Api/Properties/launchSettings.json`.

### 5. Полезные команды compose

```bash
docker compose down        # остановить (volume с данными сохраняется)
docker compose down -v     # остановить и УДАЛИТЬ данные
docker compose ps          # статус сервисов
```

## Где что лежит (коротко)

```
src/
├── StreamSphere.Domain/          Video, Channel, Comment, Playlist, User, ...
│   ├── Videos/  Channels/  Comments/  Playlists/  Users/  Subscriptions/
│   └── Shared/   Entity, ValueObjects, DomainExceptions
├── StreamSphere.Application/
│   ├── Abstractions/   порты: IUnitOfWork, репозитории, IVideoStorage, ICurrentUser
│   ├── Common/         Result, PagedRequest/PagedResult, Exceptions
│   └── Features/       Commands|Queries/<Операция>/ (Command, Handler, Validator, Response)
├── StreamSphere.Infrastructure/
│   ├── Persistence/    AppDbContext, Configurations/, Repositories/, Queries/, Migrations/
│   └── Storage/        LocalFileStorage (dev), S3FileStorage (МАКЕТ)
└── StreamSphere.Api/
    ├── Program.cs              composition root + пайплайн middleware
    ├── Controllers/ Contracts/ ExceptionHandlers/ Middleware/ Hubs/
    └── appsettings.json        dev-заглушки без секретов
```

Правила размещения нового кода — в
[`docs/where-to-put-new-code.md`](docs/where-to-put-new-code.md).

## Проверка зависимостей

```bash
dotnet list src/StreamSphere.Api/StreamSphere.Api.csproj reference
```

Api → Application + Infrastructure; Application → Domain; Domain → ни на кого.
`Application` не ссылается на `Infrastructure`/`Api`, `Domain` не содержит
`using Microsoft.*` — нарушать нельзя.
