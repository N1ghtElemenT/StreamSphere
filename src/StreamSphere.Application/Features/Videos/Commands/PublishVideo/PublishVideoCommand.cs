namespace StreamSphere.Application.Features.Videos.Commands.PublishVideo;

// Команда публикации видео. Минимальные входные данные: только ID —
// остальное Handler читает из базы через порт репозитория.
public sealed record PublishVideoCommand(Guid VideoId);
