namespace StreamSphere.Application.Abstractions.BackgroundJobs;

// ============================================================================
// ПОРТ фоновых задач. Отделение «долгой работы» от HTTP-запроса:
// пользователь не должен ждать транскодирование/отправку письма/индексацию.
//
// Разделение ответственности:
//   * ЧТО нужно сделать и когда -> Application (сценарий кладёт задачу в очередь);
//   * КАК запускать/перезапускать/повторять -> Infrastructure/host
//     (Hangfire/Quartz/Channel/BackgroundService + расписание).
//
// Пример из StreamSphere: после загрузки видео (UploadVideo) в очередь
// кладётся задача "video.transcode" — Handler при этом сразу возвращает 201,
// а статус сменится на ReadyForPublication, когда воркер доделает работу
// и вызовет video.MarkAsReadyForPublication().
// ============================================================================
public interface IBackgroundJobQueue
{
    // jobName — тип задачи ("video.transcode", "email.confirm"),
    // payload — сериализованный полезный груз (ID сущности и т.п.).
    // Простой строковый контракт намеренно: сериализация — деталь реализации.
    Task EnqueueAsync(string jobName, string payload, CancellationToken cancellationToken = default);
}
