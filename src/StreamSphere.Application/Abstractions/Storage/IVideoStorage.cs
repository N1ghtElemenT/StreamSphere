namespace StreamSphere.Application.Abstractions.Storage;

// Порт файлового хранилища: сценарий загрузки видео знает, что файл нужно
// сохранить и получить ключ, но не знает — это S3, MinIO или локальный диск.
// Детали поставщика (SDK, настройки бакета) — в Infrastructure/Storage.
public interface IVideoStorage
{
    // Возвращает storage key — ссылку на объект, которую сохраняют в БД.
    Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default);

    // Компенсация: файловый слой не участвует в транзакции БД, поэтому при
    // откате сценария файл нужно удалить явно (см. UploadVideoHandler).
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
