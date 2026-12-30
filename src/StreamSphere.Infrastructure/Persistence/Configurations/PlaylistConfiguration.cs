using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Playlists;
using StreamSphere.Domain.Users;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping Playlist -> таблица playlists.
// Коллекция элементов — часть того же агрегата, поэтому связь настраивается
// здесь: удаление плейлиста каскадно удаляет его элементы.
internal sealed class PlaylistConfiguration : IEntityTypeConfiguration<Playlist>
{
    public void Configure(EntityTypeBuilder<Playlist> builder)
    {
        builder.ToTable("playlists");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Title)
            .HasMaxLength(Playlist.TitleMaxLength)
            .IsRequired();

        builder.Property(p => p.Description)
            .HasMaxLength(1000);

        // --- Внешние ключи ---
        // Cascade: плейлист принадлежит пользователю — уходит вместе с ним.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Навигация Items хранится в backing field _items (см. Playlist);
        // удаление плейлиста каскадно удаляет строки playlist_items.
        builder.HasMany(p => p.Items)
            .WithOne()
            .HasForeignKey(i => i.PlaylistId)
            .OnDelete(DeleteBehavior.Cascade);

        // --- Индексы под частые выборки ---
        builder.HasIndex(p => p.OwnerId); // «мои плейлисты»
    }
}
