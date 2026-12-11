namespace StreamSphere.Application.Features.Videos.Commands.UploadVideo;

// Результат загрузки видео: ID и статус. Отдельный тип ответа — потому что
// контроллеру нужно только это, чтобы собрать HTTP 201 + Location.
// Пароль/секреты в такие модели никогда не попадают (см. RegisterUser).
public sealed record UploadVideoResult(Guid VideoId, string Status);
