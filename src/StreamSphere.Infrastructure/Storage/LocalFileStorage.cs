using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StreamSphere.Application.Abstractions.Storage;

namespace StreamSphere.Infrastructure.Storage;

// ============================================================================
// Локальное файловое хранилище — временная реализация порта IVideoStorage.
// Меняется на S3/MinIO без единого изменения в Application: сценарий
// UploadVideoHandler зависит только от порта, а не от конкретного SDK.
//
// Контракт с БД: SaveAsync возвращает storage key (например
// "videos/2026/12/3f2a-....mp4"), который сохраняется в строку Video.StorageKey.
// Сам бинарник в PostgreSQL НЕ попадает никогда.
// ============================================================================
internal sealed class LocalFileStorage : IVideoStorage
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<LocalFileStorage> _logger;

    public LocalFileStorage(IConfiguration configuration, ILogger<LocalFileStorage> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        // ПЛАН РЕАЛИЗАЦИИ (пакетов нет — тело заглушка):
        //   1. root = _configuration["Storage:RootPath"] (например "uploads");
        //   2. key  = $"videos/{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid()}{ext}";
        //   3. Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        //   4. await using var fs = File.Create(fullPath);
        //      await content.CopyToAsync(fs, cancellationToken);   // поток копируется как есть
        //   5. return key;   // в БД уходит ТОЛЬКО ключ, не путь и не содержимое
        //
        // Почему так: файл должен отдаваться напрямую (CDN/ presigned URL),
        // а не через приложение; смена хранилища = замена класса в DI.
        throw new NotImplementedException("Файловое хранилище будет реализовано позже (локальный диск -> S3/MinIO).");
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        // Компенсация при откате сценария (см. UploadVideoHandler): ключ
        // валидируется, чтобы из-за подделанного storageKey нельзя было
        // удалить файл вне корня хранилища (path traversal).
        //
        // ПЛАН: var fullPath = ResolveInsideRoot(storageKey);
        //       if (File.Exists(fullPath)) File.Delete(fullPath);
        _logger.LogDebug("DeleteAsync called for {StorageKey}", storageKey);
        return Task.CompletedTask;
    }
}
