using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StreamSphere.Application.Abstractions.Storage;

namespace StreamSphere.Infrastructure.Storage;

// ============================================================================
// Локальное файловое хранилище — реализация порта IVideoStorage для dev.
// Меняется на S3/MinIO без единого изменения в Application: сценарий
// UploadVideoHandler зависит только от порта, а не от конкретного SDK.
//
// Контракт с БД: SaveAsync возвращает storage key (например
// "videos/2026/12/0193f2a1-....mp4"), который сохраняется в строку Video.StorageKey.
// Сам бинарник в PostgreSQL НЕ попадает никогда.
//
// Безопасность (см. docs/middleware-and-security.md):
//   * ключ формируется СЕРВЕРОМ — имя файла клиента участвует только в расширении;
//   * расширение проверяется на недопустимые символы (path traversal через имя);
//   * при удалении путь резолвится внутри корня хранилища и проверяется
//     на «вылезание» за него — подделанный storageKey не удалит чужой файл.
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

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        var extension = GetSafeExtension(fileName);

        // Ключ — server-generated: дата для «тёплых» каталогов + UUID v7
        // (сортируется по времени, не конфликтует при параллельных загрузках).
        var key = $"videos/{DateTime.UtcNow:yyyy/MM}/{Guid.CreateVersion7()}{extension}";
        var fullPath = ResolveInsideRoot(key);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using (var file = File.Create(fullPath))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        _logger.LogDebug("Saved video file as {StorageKey}", key);
        return key;
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        // Компенсация при откате сценария (см. UploadVideoHandler).
        var fullPath = ResolveInsideRoot(storageKey);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogDebug("Deleted video file {StorageKey}", storageKey);
        }

        return Task.CompletedTask;
    }

    // Только расширение от клиента; всё остальное генерируется сервером.
    private static string GetSafeExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty);

        if (extension.Length > 0 && extension.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new InvalidOperationException("File name contains invalid characters.");
        }

        // Длина ограничена: «расширение» не должно стать вторым путём.
        if (extension.Length > 16)
        {
            throw new InvalidOperationException("File extension is too long.");
        }

        return extension;
    }

    // Резолвит ключ относительно корня хранилища и запрещает выход за его
    // пределы (защита от path traversal: "../", абсолютные пути, "..\" и т.п.).
    private string ResolveInsideRoot(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new InvalidOperationException("Storage key is required.");
        }

        var root = Path.GetFullPath(
            _configuration["Storage:RootPath"] ?? "uploads");

        var fullPath = Path.GetFullPath(Path.Combine(root, storageKey));

        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Storage key resolves outside the storage root.");
        }

        return fullPath;
    }
}
