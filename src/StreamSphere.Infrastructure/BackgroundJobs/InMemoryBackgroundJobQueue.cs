using System.Threading.Channels;
using StreamSphere.Application.Abstractions.BackgroundJobs;

namespace StreamSphere.Infrastructure.BackgroundJobs;

// ============================================================================
// In-memory очередь фоновых задач — реализация порта IBackgroundJobQueue.
//
// РОЛЬ В АРХИТЕКТУРЕ:
//   * Application (сценарий)  — кладёт задачу: "video.transcode" + payload;
//   * Infrastructure (этот класс) — хранит и отдаёт задачи воркеру;
//   * Host (BackgroundService) — читает очередь и ВЫПОЛНЯЕТ обработчики.
//
// Обработчики задач (что делать с "video.transcode") живут в Application —
// это обычные классы, запускаемые инфраструктурой по расписанию/из очереди.
// Механизм выполнения (Hangfire/Quartz/Channel/BackgroundService) —
// деталь host'а, а не сценария.
//
// МАКЕТ: потребитель не запущен — очередь только принимает.
// При реализации вместо Channel<...> можно взять Hangfire/Quartz,
// которые дают персистентность, повторы и мониторинг из коробки.
// ============================================================================
internal sealed class InMemoryBackgroundJobQueue : IBackgroundJobQueue
{
    private readonly Channel<(string JobName, string Payload)> _channel =
        Channel.CreateUnbounded<(string JobName, string Payload)>();

    public async Task EnqueueAsync(string jobName, string payload, CancellationToken cancellationToken = default)
    {
        // Простая валидация «сам себя»: очередь не должна принимать мусор.
        if (string.IsNullOrWhiteSpace(jobName))
        {
            throw new ArgumentException("Job name is required.", nameof(jobName));
        }

        await _channel.Writer.WriteAsync((jobName, payload), cancellationToken);
    }

    // Метод для BackgroundService-потребителя (будущий host-слой):
    // IAsyncEnumerable<(string JobName, string Payload)> ReadAllAsync(...)
    //   => _channel.Reader.ReadAllAsync(cancellationToken);
    //
    // Сейчас не вызывается — в макете нет фонового воркера.
}
