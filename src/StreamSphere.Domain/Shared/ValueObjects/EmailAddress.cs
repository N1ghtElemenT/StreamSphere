namespace StreamSphere.Domain.Shared.ValueObjects;

// Value Object: объект, определяемый своим значением, без отдельного ID.
// Email адрес — типичный VO: он инкапсулирует формат и нормализацию адреса.
// В Domain живёт потому, что формат и нормализация email — бизнес-правило,
// а не деталь конкретной БД или HTTP-контракта. Здесь же будет валидация
// в конструкторе/factory-методе при реализации.
public readonly record struct EmailAddress(string Value)
{
    // Неявное преобразование в string — как у VideoTitle: удобно для
    // проекций в DTO и для сравнений в запросах (Infrastructure), где
    // EF Core транслирует cast к типу колонки, а не обращение к .Value.
    public static implicit operator string(EmailAddress email) => email.Value;
}
