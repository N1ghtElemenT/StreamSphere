namespace StreamSphere.Api.Contracts.Videos;

// HTTP-контракт загрузки видео. Нужен, потому что форма multipart
// (IFormFile) отличается от UploadVideoCommand (Stream): контракт транспорта
// не должен влиять на модель сценария. Если бы форма совпала с командой,
// отдельный тип здесь был бы не нужен.
//
// Правило: Api/Contracts/ создаётся ТОЛЬКО когда HTTP-форма реально
// отличается от модели Application (multipart, route-параметры, вложенные JSON).
// Дублировать «просто так» — нельзя, см. ARCHITECTURE_README.md.
public sealed class UploadVideoRequest
{
    public Guid ChannelId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    // IFormFile живёт только здесь: тип из Microsoft.AspNetCore.Http,
    // поэтому он недоступен (и не должен быть доступен) Application/Domain.
    public IFormFile File { get; init; } = null!;
}
