using Microsoft.Extensions.Configuration;
using StreamSphere.Application.Abstractions.Storage;

namespace StreamSphere.Infrastructure.Storage;

// ============================================================================
// Адаптер S3-совместимого хранилища (AWS S3 / MinIO / Yandex Object Storage).
// ВТОРАЯ реализация того же порта IVideoStorage — наглядное доказательство
// принципа «порты и адаптеры»: замена хранилища = замена одного класса и
// одной строки в DependencyInjection.cs. Ни один Handler не меняется.
//
//   services.AddScoped<IVideoStorage, LocalFileStorage>();   // dev
//   services.AddScoped<IVideoStorage, S3FileStorage>();      // prod
//
// МАКЕТ: пакет AWSSDK.S3 не устанавливается, поэтому методы — заглушки.
// При подключении понадобятся только в Infrastructure (NuGet разрешён здесь):
//   - AWSSDK.S3;
//   - секция конфигурации "S3": ServiceUrl, Bucket, AccessKey, SecretKey;
//   - секреты — из user secrets / переменных окружения / secret store,
//     НИКОГДА не из Git и не из appsettings.json в репозитории.
// ============================================================================
internal sealed class S3FileStorage : IVideoStorage
{
    private readonly IConfiguration _configuration;

    public S3FileStorage(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        // ПЛАН РЕАЛИЗАЦИИ:
        //   var bucket = _configuration["S3:Bucket"];
        //   var key = $"videos/{Guid.NewGuid()}{Path.GetExtension(fileName)}";
        //   var request = new PutObjectRequest { BucketName = bucket, Key = key,
        //       InputStream = content, AutoCloseStream = false };
        //   await _s3Client.PutObjectAsync(request, cancellationToken);
        //   return key;
        //
        // Авто-closing потока отключаем: контроллер владеет Stream из IFormFile.
        throw new NotImplementedException("S3/MinIO-хранилище подключается при реализации (NuGet AWSSDK.S3).");
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        // ПЛАН: DeleteObjectAsync(Bucket, storageKey) — ключ сначала
        // валидируется по префиксу "videos/", чтобы не выйти за пределы бакета.
        throw new NotImplementedException("S3/MinIO-хранилище подключается при реализации.");
    }
}
