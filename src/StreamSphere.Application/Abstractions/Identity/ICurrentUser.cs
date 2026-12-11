namespace StreamSphere.Application.Abstractions.Identity;

// Порт «текущий пользователь»: сценарии читают идентичность из аутентифицированного
// запроса, не зная про HttpContext, JWT или cookie. Реализация — Infrastructure/Identity.
public interface ICurrentUser
{
    Guid? UserId { get; }

    bool IsAuthenticated { get; }
}
