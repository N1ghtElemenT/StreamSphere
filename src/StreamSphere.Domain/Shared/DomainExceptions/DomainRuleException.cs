namespace StreamSphere.Domain.Shared.DomainExceptions;

// Исключение доменного правила (инварианта). Бросается сущностями и доменными
// сервисами, когда операция нарушает бизнес-правило (например, публикация
// видео, которое не готово). Живёт в Domain, потому что это язык предметной
// области; слой Application ловит его и превращает в Result, а Api — в HTTP-статус.
public sealed class DomainRuleException : Exception
{
    public DomainRuleException(string message) : base(message)
    {
    }
}
