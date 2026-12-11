namespace StreamSphere.Application.Features.Chat.GetRecentMessages;

// Элемент ленты чата для клиента. Отдельный тип от ChatMessage (модель порта):
// наружу отдаём только то, что нужно UI, и не тащим детали хранения.
public sealed record ChatMessageResponse(
    Guid Id,
    Guid RoomId,
    Guid AuthorId,
    string Text,
    DateTime CreatedAtUtc);
