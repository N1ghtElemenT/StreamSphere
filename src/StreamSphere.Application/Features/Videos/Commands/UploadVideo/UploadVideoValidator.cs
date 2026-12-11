using StreamSphere.Domain.Shared.ValueObjects;

namespace StreamSphere.Application.Features.Videos.Commands.UploadVideo;

// Валидация ВХОДНЫХ данных загрузки: форма, размеры, обязательность полей.
// Это НЕ бизнес-правило «можно ли опубликовать» — оно живёт в Video.Publish().
//
// Где проходит граница:
//   * Validator (здесь)      — «что вообще допустимо принять от клиента»;
//                              ошибки -> ValidationException -> HTTP 400.
//   * Domain (Video/Channel) — «корректно ли состояние предметной области»;
//                              ошибки -> DomainRuleException -> HTTP 409.
//   * Handler (оркестрация)  — «кто делает, в каком порядке, с какими портами»;
//                              отказы -> Result -> 401/403/404/409.
//
// Простой класс без интерфейса: подменять тут нечего, логика тривиальна
// и покрывается unit-тестами напрямую (см. docs/testing-strategy.md).
public sealed class UploadVideoValidator
{
    public const long MaxFileSizeBytes = 500_000_000; // 500 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".webm", ".mov", ".mkv"
    };

    public IReadOnlyList<string> Validate(UploadVideoCommand command)
    {
        var errors = new List<string>();

        if (command.ChannelId == Guid.Empty)
        {
            errors.Add("ChannelId is required.");
        }

        // Длина заголовка дублирует правило VideoTitle — здесь только грубая
        // проверка «пусто/слишком длинно», чтобы не грузить сущность ради 400.
        // Полная нормализация — в VideoTitle.Create (Domain).
        if (string.IsNullOrWhiteSpace(command.Title))
        {
            errors.Add("Title is required.");
        }
        else if (command.Title.Trim().Length > VideoTitle.MaxLength)
        {
            errors.Add($"Title must be {VideoTitle.MaxLength} characters or fewer.");
        }

        if (command.Content is null)
        {
            errors.Add("Video file is required.");
        }

        if (string.IsNullOrWhiteSpace(command.FileName))
        {
            errors.Add("File name is required.");
        }
        else
        {
            var extension = Path.GetExtension(command.FileName);

            // Защита от загрузки исполняемых файлов: расрешён белый список,
            // а не чёрный (нельзя блокировать «.exe» — завтра появится новый).
            if (!AllowedExtensions.Contains(extension))
            {
                errors.Add($"File type '{extension}' is not allowed.");
            }
        }

        return errors;
    }
}
