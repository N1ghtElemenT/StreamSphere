namespace StreamSphere.Application.Features.Chat.GetRecentMessages;

// Запрос истории комнаты чата. take ограничивается здесь (не в SQL-строке),
// чтобы вызывающий код не мог запросить «миллион сообщений за раз».
public sealed record GetRecentMessagesQuery(Guid RoomId, int Take = 50);
