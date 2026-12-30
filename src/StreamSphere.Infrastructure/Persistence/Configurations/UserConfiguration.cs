using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StreamSphere.Domain.Shared.ValueObjects;
using StreamSphere.Domain.Users;

namespace StreamSphere.Infrastructure.Persistence.Configurations;

// Mapping User -> таблица users.
// Email — Value Object: конвертер хранит в колонке строку, а в CLR — EmailAddress.
// Хэша пароля здесь нет: в Domain его нет принципиально (см. User.cs),
// появится в Infrastructure при подключении Identity.
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email)
            .HasConversion(e => e.Value, v => new EmailAddress(v))
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(u => u.DisplayName)
            .HasMaxLength(User.DisplayNameMaxLength)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .HasMaxLength(16);

        // Email — идентичность пользователя: уникален на всей платформе.
        builder.HasIndex(u => u.Email)
            .IsUnique();
    }
}
