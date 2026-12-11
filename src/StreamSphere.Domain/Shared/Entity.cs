namespace StreamSphere.Domain.Shared;

// Общий базовый тип для всех доменных сущностей: единый идентификатор и время создания.
// Находится в Domain, потому что это чистое бизнес-понятие (объект с идентичностью),
// а не техническая деталь EF Core. Если для части сущностей базовый тип не нужен,
// их можно определять без наследования — создаём Entity только при реальной пользе.
public abstract class Entity
{
    public Guid Id { get; protected set; }

    public DateTime CreatedAtUtc { get; protected set; }
}
