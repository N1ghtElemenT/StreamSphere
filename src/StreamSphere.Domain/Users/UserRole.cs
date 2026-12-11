namespace StreamSphere.Domain.Users;

// Роли пользователей. Enum в Domain, а не строка в БД: роль — часть
// предметной модели, её значения фиксируются в коде и проверяются бизнес-правилами.
public enum UserRole
{
    Viewer = 0,
    Creator = 1,
    Moderator = 2,
    Admin = 3
}
