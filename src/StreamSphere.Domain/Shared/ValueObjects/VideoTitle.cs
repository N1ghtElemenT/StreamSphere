using StreamSphere.Domain.Shared.DomainExceptions;

namespace StreamSphere.Domain.Shared.ValueObjects;

// Value Object заголовка видео: второй пример VO рядом с EmailAddress.
// Пока это просто строка — но завёрнутая в тип, который сам себя валидирует.
//
// Зачем нужен отдельный тип, а не string:
//   1. Правило «заголовок 1..120 символов» живёт ровно в одном месте — здесь,
//      а не размазано по валидаторам, Handler'ам и SQL-ограничениям.
//   2. Сделать «пустой» или слишком длинный заголовок можно только через
//      Create(), который бросает DomainRuleException — сущность не получит мусор.
//   3. В сигнатуре методов читается намерение: Video.Create(..., VideoTitle title, ...)
//      в отличие от безликого string.
//
// Связь с EF Core (конкретная деталь — лежит в Infrastructure):
//   builder.Property(x => x.Title).HasConversion(t => t.Value, v => VideoTitle.Create(v))
//          .HasMaxLength(120);
// Value Object хранится в БД как обычная строка — Domain об этом не знает.
public readonly record struct VideoTitle
{
    public const int MaxLength = 120;

    private VideoTitle(string value)
    {
        Value = value;
    }

    public string Value { get; }

    // Единственная точка создания: проверяет правило и возвращает экземпляр.
    public static VideoTitle Create(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new DomainRuleException("Video title is required.");
        }

        if (trimmed.Length > MaxLength)
        {
            throw new DomainRuleException($"Video title must be {MaxLength} characters or fewer.");
        }

        return new VideoTitle(trimmed);
    }

    public override string ToString() => Value;

    // Неявное преобразование в string: удобно для проекций в Response/DTO,
    // при этом исходное поле в Domain остаётся типизированным.
    public static implicit operator string(VideoTitle title) => title.Value;
}
