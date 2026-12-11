namespace StreamSphere.Application.Features.Users.Queries.GetUserById;

// Ответ профиля. Не содержит email-пароля и прочих чувствительных полей —
// наружу отдаётся только то, что разрешено показывать по контракту API.
public sealed record UserProfileResponse(
    Guid Id,
    string DisplayName,
    string Role,
    DateTime CreatedAtUtc);
