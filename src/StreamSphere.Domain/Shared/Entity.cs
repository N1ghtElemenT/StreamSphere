namespace StreamSphere.Domain.Shared;

// Общий базовый тип для всех доменных сущностей: единый идентификатор и время создания.
// Находится в Domain, потому что это чистое бизнес-понятие (объект с идентичностью),
// а не техническая деталь EF Core.
//
// Id создаётся через Guid.CreateVersion7() — UUID v7: монотонно растущий,
// сортируемый по времени (в отличие от random v4), поэтому хорошо ложится
// на первичные ключи PostgreSQL и не фрагментирует индексы.
// Создаётся в конструкторе один раз — фабричные методы сущностей его не задают.
//
// EF Core materialization: приватный/protected конструктор вызывается и при
// чтении строки из БД, после чего EF перезаписывает Id/CreatedAtUtc значениями
// из выборки — порядок безопасен.
public abstract class Entity
{
    protected Entity()
    {
        Id = Guid.CreateVersion7();
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; protected set; }

    public DateTime CreatedAtUtc { get; protected set; }
}
