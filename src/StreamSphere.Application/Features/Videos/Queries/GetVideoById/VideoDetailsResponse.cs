namespace StreamSphere.Application.Features.Videos.Queries.GetVideoById;

// Ответ запроса «страница видео». Специфичен экрану подробной страницы:
// содержит только нужные поля, а не все свойства сущности Video.
// Это read model: DTO проецируется в Query-хендлере, доменная сущность наружу не уходит.
public sealed record VideoDetailsResponse(
    Guid Id,
    string Title,
    string? Description,
    Guid ChannelId,
    string ChannelName,
    string Status,
    long ViewCount,
    DateTime CreatedAtUtc);
