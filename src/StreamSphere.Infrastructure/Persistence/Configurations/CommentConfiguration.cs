using StreamSphere.Domain.Comments;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Конфигурация таблицы комментариев: ключи, ограничения длины,
// индекс по VideoId (лента комментариев видео читается часто).
// МАКЕТ: при подключении EF Core класс станет IEntityTypeConfiguration<Comment>.
internal sealed class CommentConfiguration
{
}
