using Microsoft.Extensions.Configuration;
using StreamSphere.Application.Abstractions.Caching;

namespace StreamSphere.Infrastructure.Caching;

// ============================================================================
// Redis-реализация кэша — вторая реализация порта ICacheService.
// Сценарий кэширования (например, кэш каталога в SearchVideosHandler) написан
// ОДИН раз против порта; переключение no-op -> Redis -> MemoryCache — это
// замена одной строки в DependencyInjection.cs, а не правка сценариев.
//
//   services.AddScoped<ICacheService, NullCacheService>();   // dev/макет
//   services.AddScoped<ICacheService, RedisCacheService>();  // prod, несколько инстансов
//
// Когда Redis вообще нужен: несколько экземпляров приложения (in-memory кэш
// у каждого свой), дорогие запросы, общая очередь. Для одного процесса
// хватает MemoryCache — ставить Redis «просто потому что модно» не нужно.
//
// МАКЕТ: пакет StackExchange.Redis не устанавливается — методы-заглушки.
// Секреты подключения (ConnectionString) — из переменных окружения/secret store.
// ============================================================================
internal sealed class RedisCacheService : ICacheService
{
    private readonly IConfiguration _configuration;

    public RedisCacheService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        // ПЛАН: подключение через ConnectionMultiplexer (singleton),
        // десериализация JSON -> T, возврат default при miss.
        throw new NotImplementedException("Redis-кэш подключается при реализации (NuGet StackExchange.Redis).");
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        // ПЛАН: StringSetAsync с TTL; ключи — с префиксом "streamsphere:"
        // и именованием по сценарию, например "video:details:{id}".
        throw new NotImplementedException("Redis-кэш подключается при реализации.");
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        // ПЛАН: KeyDeleteAsync; инвалидация — по событию изменения сущности
        // (например, после SaveChanges в PublishVideoHandler).
        throw new NotImplementedException("Redis-кэш подключается при реализации.");
    }
}
