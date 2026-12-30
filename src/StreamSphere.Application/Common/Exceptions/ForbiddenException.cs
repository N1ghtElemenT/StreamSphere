namespace StreamSphere.Application.Common.Exceptions;

// Доступ запрещён: аутентификация есть, прав на ресурс нет (ресурсная
// авторизация — «свой ли это ресурс?»). Бросается Handler'ом после проверки
// владения/роли; GlobalExceptionHandler в Api превращает её в HTTP 403.
// Общий тип всех Features — поэтому в Common/Exceptions.
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message)
        : base(message)
    {
    }
}
