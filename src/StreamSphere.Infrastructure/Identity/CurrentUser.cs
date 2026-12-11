using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using StreamSphere.Application.Abstractions.Identity;

namespace StreamSphere.Infrastructure.Identity;

// Реализация порта ICurrentUser: читает идентичность из аутентифицированного
// HttpContext (claims). Application не видит ни HttpContext, ни JWT — только
// UserId/IsAuthenticated. Определяет ID из клейма, а не доверяет ему от клиента:
// подделать клейм невозможно без валидной подписи токена.
internal sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;
}
