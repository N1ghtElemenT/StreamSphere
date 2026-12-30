namespace StreamSphere.Application.Common.Exceptions;

// Ресурс не найден. Бросается Handler'ом/сервисом сценария, когда обращение
// к порту не вернуло объект (например, GetByIdAsync -> null), а сценарий
// предпочитает прервать выполнение исключением, а не возвращать Result.
// GlobalExceptionHandler в Api превращает её в HTTP 404 с ProblemDetails.
// Общий тип всех Features — поэтому в Common/Exceptions.
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string resourceName, object key)
        : base($"{resourceName} '{key}' was not found.")
    {
    }
}
