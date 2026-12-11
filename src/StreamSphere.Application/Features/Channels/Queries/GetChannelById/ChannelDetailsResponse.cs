namespace StreamSphere.Application.Features.Channels.Queries.GetChannelById;

// Ответ карточки канала: поля, нужные экрану, включая счётчик подписчиков.
public sealed record ChannelDetailsResponse(
    Guid Id,
    string Name,
    string? Description,
    long SubscriberCount,
    DateTime CreatedAtUtc);
