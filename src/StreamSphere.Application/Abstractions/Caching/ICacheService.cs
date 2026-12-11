namespace StreamSphere.Application.Abstractions.Caching;

// Порт кэширования: сценарии (например, каталог видео) могут кэшировать
// результаты, не зная, это in-memory кэш или Redis. Пустая реализация-заглушка
// живёт в Infrastructure/Caching — подключается при реальной потребности.
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
