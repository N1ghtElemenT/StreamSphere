namespace StreamSphere.Application.Features.Videos.Queries.GetVideoById;

// Запрос (CQRS): только чтение, состояние не меняется. В отличие от Command,
// не несёт потоков файлов и данных для изменения — только параметры чтения.
public sealed record GetVideoByIdQuery(Guid VideoId);
