using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Channels;
using StreamSphere.Domain.Subscriptions;
using StreamSphere.Domain.Users;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping Subscription -> таблица subscriptions.
// Ключевая гарантия схемы: одна строка на пару (SubscriberId, ChannelId) —
// уникальный индекс не даёт создать дубликат подписки даже при гонке
// двух одновременных запросов (проверка «уже подписан?» в Handler'е —
// только для красивого 409, индекс — для целостности данных).
internal sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions");

        builder.HasKey(s => s.Id);

        builder.HasIndex(s => new { s.SubscriberId, s.ChannelId })
            .IsUnique();

        // --- Внешние ключи ---
        // Cascade в обе стороны: подписка — производная сущность,
        // уходит вместе с пользователем или каналом.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.SubscriberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Channel>()
            .WithMany()
            .HasForeignKey(s => s.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.ChannelId); // «подписчики канала»
    }
}
