using StreamSphere.Domain.Videos;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Правило отображения сущности Video на таблицу и столбцы БД.
// Находится в Infrastructure, потому что это деталь конкретной СУБД/ORM:
// доменное понятие Video не должно знать про таблицы и индексы.
//
// МАКЕТ: EF Core не установлен. При подключении класс станет:
//   internal sealed class VideoConfiguration : IEntityTypeConfiguration<Video>
//   {
//       public void Configure(EntityTypeBuilder<Video> builder)
//       {
//           builder.HasKey(x => x.Id);
//
//           // Value Object VideoTitle хранится строкой: конвертер описывает,
//           // как превратить тип домена в колонку и обратно (см. VideoTitle).
//           builder.Property(x => x.Title)
//                  .HasConversion(t => t.Value, v => Shared.ValueObjects.VideoTitle.Create(v))
//                  .HasMaxLength(Shared.ValueObjects.VideoTitle.MaxLength)
//                  .IsRequired();
//
//           builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
//           builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
//           builder.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(16);
//
//           builder.HasIndex(x => new { x.ChannelId, x.CreatedAtUtc }); // лента канала
//           builder.HasIndex(x => x.Status);                            // очереди модерации
//
//           builder.HasOne<Channel>().WithMany()
//               .HasForeignKey(x => x.ChannelId)
//               .OnDelete(DeleteBehavior.Restrict); // не удалять канал вместе с видео молча
//       }
//   }
// Конфигурации подключаются автоматически через ApplyConfigurationsFromAssembly
// в AppDbContext.OnModelCreating (см. AppDbContext.cs).
//
// ПРАВИЛО РАЗМЕЩЕНИЯ: длина колонки, индекс, FK-поведение — про БД, а не про
// предметную область, поэтому здесь; «что такое Video и когда его можно
// опубликовать» — в Domain/Videos/Video.cs.
internal sealed class VideoConfiguration
{
}
