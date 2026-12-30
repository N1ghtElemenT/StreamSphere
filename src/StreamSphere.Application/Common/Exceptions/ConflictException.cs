namespace StreamSphere.Application.Common.Exceptions;

// Конфликт состояния: операция не может быть выполнена при текущем состоянии
// ресурса (дубликат, нарушение бизнес-правила на уровне сценария).
// Отличие от DomainRuleException: это отказ Application-слоя, а не инварианта
// сущности; наружу оба уходят одинаково — HTTP 409 (GlobalExceptionHandler).
// Общий тип всех Features — поэтому в Common/Exceptions.
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
