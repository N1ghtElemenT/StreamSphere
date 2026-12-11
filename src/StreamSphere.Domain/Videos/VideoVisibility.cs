namespace StreamSphere.Domain.Videos;

// Видимость видео — бизнес-правило доступа: Public видят все,
// Unlisted — по ссылке, Private — только владелец. Проверка доступа
// выполняется в Application по этому значению, а не доверяется клиенту.
public enum VideoVisibility
{
    Public = 0,
    Unlisted = 1,
    Private = 2
}
