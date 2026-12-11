using StreamSphere.Application.Abstractions.Caching;

namespace StreamSphere.Infrastructure.Caching;

// Заглушка кэша: всегда промах. Нужна, чтобы Application уже зависел от
// порта ICacheService, а подключение Redis/MemoryCache было заменой
// реализации в DI, а не правкой сценариев. Место для будущей реализации:
// InMemoryCacheService (MemoryCache) или RedisCacheService (StackExchange.Redis).
internal sealed class NullCacheService : ICacheService
{
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        // МАКЕТ: всегда промах — кэш отключён.
        return Task.FromResult<T?>(default);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        // МАКЕТ: no-op, кэширование не реализовано.
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        // МАКЕТ: no-op.
        return Task.CompletedTask;
    }
}
