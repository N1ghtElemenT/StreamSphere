using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Channels;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping Channel -> таблица channels.
// Детали конкретной БД (длины, индексы, FK) живут здесь, а не в Domain:
// сущность Channel не должна знать про таблицы и индексы.
internal sealed class ChannelConfiguration : IEntityTypeConfiguration<Channel>
{
    public void Configure(EntityTypeBuilder<Channel> builder)
    {
        builder.ToTable("channels");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .HasMaxLength(Channel.NameMaxLength)
            .IsRequired();

        builder.Property(c => c.Description)
            .HasMaxLength(1000);

        // Лента каналов владельца и поиск по владельцу — частые выборки.
        builder.HasIndex(c => c.OwnerId);

        // Уникальное имя не требуется (у разных владельцев может совпадать),
        // но OwnerId + Name удобно для быстрого поиска «канал с таким-то именем».
        builder.HasIndex(c => new { c.OwnerId, c.Name });
    }
}
