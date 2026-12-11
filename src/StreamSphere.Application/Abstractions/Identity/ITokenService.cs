namespace StreamSphere.Application.Abstractions.Identity;

// Порт выпуска токенов аутентификации: сценарий регистрации/входа просит
// сгенерировать access token, не зная про JWT-библиотеку и ключи подписи.
// Реализация (JWT) — в Infrastructure/Identity; здесь только контракт.
public interface ITokenService
{
    Task<string> GenerateAccessTokenAsync(Guid userId, CancellationToken cancellationToken = default);
}
