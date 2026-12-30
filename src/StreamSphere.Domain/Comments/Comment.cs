using StreamSphere.Domain.Shared;
using StreamSphere.Domain.Shared.DomainExceptions;
using StreamSphere.Domain.Users;

namespace StreamSphere.Domain.Comments;

// Комментарий к видео. Здесь — доменные правила текста и владения:
// длина, автор, редактирование/удаление чужого комментария.
// Наличие самого видео (VideoId существует?) проверяет Application — это
// обращение к другому агрегату через репозиторий, а не инвариант Comment.
public sealed class Comment : Entity
{
    public const int TextMaxLength = 1000;

    public Guid VideoId { get; private set; }

    public Guid AuthorId { get; private set; }

    public string Text { get; private set; } = string.Empty;

    // Время последнего редактирования: default, пока Edit() ни разу не вызывался.
    public DateTime UpdatedAtUtc { get; private set; }

    private Comment()
    {
    }

    public static Comment Create(Guid videoId, Guid authorId, string text)
    {
        if (videoId == Guid.Empty)
        {
            throw new DomainRuleException("Video is required.");
        }

        if (authorId == Guid.Empty)
        {
            throw new DomainRuleException("Comment author is required.");
        }

        // Id и CreatedAtUtc задаёт базовый Entity (Guid.CreateVersion7).
        return new Comment
        {
            VideoId = videoId,
            AuthorId = authorId,
            Text = NormalizeText(text)
        };
    }

    // Правило владения живёт В сущности: редактировать может только автор.
    // Handler лишь передаёт сюда идентичность действующего лица —
    // сама проверка не зависит ни от HTTP, ни от БД.
    public void Edit(Guid actingUserId, string newText)
    {
        if (actingUserId != AuthorId)
        {
            throw new DomainRuleException("Only the author can edit a comment.");
        }

        Text = NormalizeText(newText);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    // Удаление: автор — всегда, модератор/админ — по правилам платформы.
    // UserRole передаётся из Application (откуда он известен), решение — здесь.
    public void Delete(Guid actingUserId, UserRole actorRole)
    {
        var isAuthor = actingUserId == AuthorId;
        var isModerator = actorRole is UserRole.Moderator or UserRole.Admin;

        if (!isAuthor && !isModerator)
        {
            throw new DomainRuleException("Only the author or a moderator can delete this comment.");
        }

        // Физическое удаление строки выполняет Infrastructure при SaveChanges:
        // Domain просто фиксирует допустимость операции.
        IsDeleted = true;
    }

    // Мягкое удаление: строка остаётся для модерации/аудита.
    public bool IsDeleted { get; private set; }

    private static string NormalizeText(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainRuleException("Comment text is required.");
        }

        if (trimmed.Length > TextMaxLength)
        {
            throw new DomainRuleException($"Comment must be {TextMaxLength} characters or fewer.");
        }

        return trimmed;
    }
}
