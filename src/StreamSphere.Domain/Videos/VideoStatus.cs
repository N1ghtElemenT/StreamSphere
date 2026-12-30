namespace StreamSphere.Domain.Videos;

// Жизненный цикл видео. Значения статусов — бизнес-понятия:
// переходы между ними контролируются методами Video, а не произвольной записью из БД.
//
//   Draft -> Processing -> ReadyForPublication -> Published   (конвейер обработки)
//   Processing -> Rejected, Rejected -> Processing            (модерация)
//   любой -> Blocked -> Draft                                 (блокировка модератором,
//                                                             разблокировка возвращает в Draft)
public enum VideoStatus
{
    Draft = 0,
    Processing = 1,
    ReadyForPublication = 2,
    Published = 3,
    Rejected = 4,
    Blocked = 5
}
