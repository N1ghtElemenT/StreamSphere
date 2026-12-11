namespace StreamSphere.Domain.Videos.Events;

// Доменное событие: факт «видео опубликовано», уже свершившийся в предметной области.
// Записывается в Domain, потому что это бизнес-факт. Диспетчеризация событий
// (если понадобится) будет во внешнем слое — сам Domain не знает про шину сообщений.
public sealed record VideoPublished(Guid VideoId, Guid ChannelId, DateTime PublishedAtUtc);
