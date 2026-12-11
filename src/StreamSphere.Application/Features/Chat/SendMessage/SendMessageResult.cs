namespace StreamSphere.Application.Features.Chat.SendMessage;

// Ответ сценария отправки: что сохранилось (ID сообщения, время).
// После успешного Handle веб-слой (SignalR-хаб в Api) рассылает это
// участникам комнаты — доставка сообщения и его сохранение разделены:
// Application отвечает за «сохранилось и корректно», Api — за «кому ушло».
public sealed record SendMessageResult(Guid MessageId, Guid RoomId, Guid AuthorId, string Text, DateTime CreatedAtUtc);
