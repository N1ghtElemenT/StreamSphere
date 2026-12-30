using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Playlists;
using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping PlaylistItem -> таблица playlist_items.
// Связь с Playlist настраивается в PlaylistConfiguration (сторона владения —
// агрегат); здесь — ограничения самой строки и индексы.
internal sealed class PlaylistItemConfiguration : IEntityTypeConfiguration<PlaylistItem>
{
    public void Configure(EntityTypeBuilder<PlaylistItem> builder)
    {
        builder.ToTable("playlist_items");

        builder.HasKey(i => i.Id);

        // Уникальность пары: одно видео не может встречаться в плейлисте дважды
        // (правило дубликата живёт в Playlist.AddVideo, здесь — его отражение
        // в схеме БД: даже гонка двух запросов не вставит дубликат).
        builder.HasIndex(i => new { i.PlaylistId, i.VideoId })
            .IsUnique();

        // Позиция уникальна внутри плейлиста: порядок без «дыр» и коллизий.
        builder.HasIndex(i => new { i.PlaylistId, i.Order })
            .IsUnique();

        // Cascade: при удалении видео оно исчезает из плейлистов
        // (иначе — ссылки на несуществующий объект).
        builder.HasOne<Video>()
            .WithMany()
            .HasForeignKey(i => i.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
