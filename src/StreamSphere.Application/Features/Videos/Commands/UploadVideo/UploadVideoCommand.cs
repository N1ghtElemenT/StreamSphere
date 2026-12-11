namespace StreamSphere.Application.Features.Videos.Commands.UploadVideo;

// Команда загрузки видео (upload). Сценарий A/C из обучающего примера —
// самый подробный в проекте, см. docs/request-lifecycle.md.
//
// Важно: HTTP-тип IFormFile сюда НЕ попадает. Контроллер (Api) извлекает
// поток из multipart-формы и кладёт его в команду: Application работает
// с Stream + метаданными и не знает про HTTP, браузеры и multipart.
// Это позволяет вызывать тот же Handler из очереди, консольного воркера
// или SignalR-хаба без единого изменения.
public sealed record UploadVideoCommand(
    Guid ChannelId,
    string Title,
    string? Description,
    Stream Content,
    string FileName);
