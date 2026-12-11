namespace StreamSphere.Application.Common.Exceptions;

// Ошибка валидации входных данных сценария. Бросается Handler'ом после вызова
// Validator'а; GlobalExceptionHandler в Api превращает её в HTTP 400
// с перечнем ошибок. Общий тип всех Features — поэтому в Common/Exceptions.
public sealed class ValidationException : Exception
{
    public ValidationException(IReadOnlyList<string> errors)
        : base(string.Join("; ", errors))
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}
