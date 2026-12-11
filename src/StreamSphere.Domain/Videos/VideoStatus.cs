namespace StreamSphere.Domain.Videos;

// Жизненный цикл видео. Значения статусов — бизнес-понятия:
// переходы между ними контролируются методами Video, а не произвольной записью из БД.
public enum VideoStatus
{
    Draft = 0,
    Processing = 1,
    ReadyForPublication = 2,
    Published = 3,
    Rejected = 4
}
