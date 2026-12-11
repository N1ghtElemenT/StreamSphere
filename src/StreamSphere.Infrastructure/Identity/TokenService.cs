using StreamSphere.Application.Abstractions.Identity;

namespace StreamSphere.Infrastructure.Identity;

// Техническая часть выпуска токенов: подпись JWT, issuer/audience, срок жизни.
// Ключи и параметры берутся из конфигурации/secret store — никогда из Git
// или frontend. Application просит «токен для пользователя», не зная про JWT.
//
// МАКЕТ: пакет JWT-библиотеки не устанавливается, метод — заглушка.
// При реализации здесь будет создание signing credentials и генерация
// access token с claims (id, role).
internal sealed class TokenService : ITokenService
{
    public Task<string> GenerateAccessTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // МАКЕТ: здесь будет JWT, подписанный секретным ключом из конфигурации.
        throw new NotImplementedException("Выпуск токенов будет реализован при подключении JWT.");
    }
}
