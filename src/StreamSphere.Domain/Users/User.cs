using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;
using StreamSphere.Domain.Shared.ValueObjects;

namespace StreamSphere.Domain.Users;

// Пользователь платформы. Важное архитектурное решение: здесь нет пароля —
// хранение и хэширование секретов это задача внешней подсистемы
// (ASP.NET Core Identity / Infrastructure), а не предметной области.
// Domain знает про «адрес электронной почты» (Value Object EmailAddress),
// но не знает про SMTP, JWT и хэш-алгоритмы.
public sealed class User : Entity
{
    public const int DisplayNameMaxLength = 50;

    public EmailAddress Email { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    // Дата последней активности — обновляется Application-сценарием,
    // не доменным правилом: единица измерения здесь — «событие продукта».
    public DateTime? LastSeenAtUtc { get; private set; }

    // EF Core materialization: приватный конструктор без логики.
    private User()
    {
    }

    public static User Create(EmailAddress email, string displayName, UserRole role = UserRole.Viewer)
    {
        if (string.IsNullOrWhiteSpace(email.Value))
        {
            throw new DomainRuleException("Email is required.");
        }

        return new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = NormalizeDisplayName(displayName),
            Role = role,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    // Смена отображаемого имени: тот же нормализатор, что и при создании.
    public void ChangeDisplayName(string displayName)
    {
        DisplayName = NormalizeDisplayName(displayName);
    }

    // Роли — привилегии, их нельзя «присвоить себе» через этот метод из UI:
    // вызывать может только Admin/Moderator-сценарий Application, который уже
    // проверил права. Domain лишь гарантирует легальный переход роли.
    public void ChangeRole(UserRole newRole, UserRole actorRole)
    {
        var actorCanPromote = actorRole is UserRole.Admin or UserRole.Moderator;

        if (!actorCanPromote)
        {
            throw new DomainRuleException("Only a moderator or admin can change roles.");
        }

        Role = newRole;
    }

    public void MarkSeen(DateTime atUtc)
    {
        LastSeenAtUtc = atUtc;
    }

    private static string NormalizeDisplayName(string? displayName)
    {
        var trimmed = displayName?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainRuleException("Display name is required.");
        }

        if (trimmed.Length > DisplayNameMaxLength)
        {
            throw new DomainRuleException($"Display name must be {DisplayNameMaxLength} characters or fewer.");
        }

        return trimmed;
    }
}
