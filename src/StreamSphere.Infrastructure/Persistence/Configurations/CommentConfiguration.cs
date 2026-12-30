using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Comments;
using StreamSphere.Domain.Users;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping Comment -> таблица comments.
// Индексы — под ленту комментариев видео (сортировка по дате) и модерацию
// (комментарии автора). Мягкое удаление (IsDeleted) скрыто глобальным
// фильтром запросов: строка остаётся для аудита, но в выборки не попадает.
internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("comments");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Text)
            .HasMaxLength(Comment.TextMaxLength)
            .IsRequired();

        // Мягкое удаление: при чтении комментарии с IsDeleted = true
        // исключаются автоматически (глобальный фильтр).
        builder.HasQueryFilter(c => !c.IsDeleted);

        // --- Внешние ключи ---
        // Cascade: комментарий принадлежит видео — вместе с видео уходят и
        // его комментарии (иначе — «осиротевшие» строки без предмета).
        builder.HasOne<Video>()
            .WithMany()
            .HasForeignKey(c => c.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict: автора нельзя удалить, пока его комментарии существуют, —
        // решение о судьбе контента должно быть явным, а не «побочным эффектом».
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        // --- Индексы под частые выборки ---
        builder.HasIndex(c => new { c.VideoId, c.CreatedAtUtc }); // лента комментариев видео
        builder.HasIndex(c => c.AuthorId);                        // «мои комментарии», модерация
    }
}
