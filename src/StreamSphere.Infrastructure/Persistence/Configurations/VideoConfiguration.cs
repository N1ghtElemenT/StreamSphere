using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Channels;
using StreamSphere.Domain.Videos;
using StreamSphere.Domain.Shared.ValueObjects;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping Video -> таблица videos.
//
// ПРАВИЛО РАЗМЕЩЕНИЯ: длина колонки, индекс, FK-поведение — про БД, а не про
// предметную область, поэтому здесь; «что такое Video и когда его можно
// опубликовать» — в Domain/Videos/Video.cs.
//
// Value Object VideoTitle хранится строкой: конвертер описывает, как превратить
// тип домена в колонку и обратно (см. VideoTitle). Запросы по заголовку в SQL
// выполняются через приведение к string — см. VideoRepository.SearchAsync.
internal sealed class VideoConfiguration : IEntityTypeConfiguration<Video>
{
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        builder.ToTable("videos");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Title)
            .HasConversion(t => t.Value, s => VideoTitle.Create(s))
            .HasMaxLength(VideoTitle.MaxLength)
            .IsRequired();

        builder.Property(v => v.Description)
            .HasMaxLength(5000);

        // В БД — только ссылка на объект в хранилище, сам файл никогда не попадает
        // в PostgreSQL (см. UploadVideoHandler / IVideoStorage).
        builder.Property(v => v.StorageKey)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(v => v.Duration)
            .IsRequired();

        // Статусы и видимость храним строками: читаемый SQL, значения enum
        // не «замораживаются» числами (реордenum не ломает данные).
        builder.Property(v => v.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(v => v.Visibility)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(v => v.RejectionReason)
            .HasMaxLength(500);

        builder.Property(v => v.BlockReason)
            .HasMaxLength(500);

        // --- Внешние ключи ---
        // Restrict: канал нельзя удалить «молча» вместе с его видео —
        // сначала явное решение о судьбе контента.
        builder.HasOne(v => v.Channel)
            .WithMany()
            .HasForeignKey(v => v.ChannelId)
            .OnDelete(DeleteBehavior.Restrict);

        // --- Индексы под частые выборки ---
        builder.HasIndex(v => new { v.ChannelId, v.CreatedAtUtc }); // лента канала
        builder.HasIndex(v => v.Status);                            // очередь модерации
        builder.HasIndex(v => v.CreatedAtUtc);                      // сортировка каталога
    }
}
