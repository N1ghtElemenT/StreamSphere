namespace StreamSphere.Application.Abstractions.Email;

// ============================================================================
// ПОРТ отправки почты. Пример внешней зависимости, которая НЕ является
// предметной областью: Application знает «что отправить», но не знает SMTP,
// SendGrid или почтовый ящик.
//
// Размещение: интерфейс — здесь (Application/Abstractions/Email),
// реализация — Infrastructure/Email/SmtpEmailSender, регистрация —
// Infrastructure/DependencyInjection.cs. Тот же паттерн, что у IVideoStorage.
//
// Кто использует: сценарии Users (подтверждение почты, сброс пароля),
// Channels (уведомления). Результат отправки для пользователя НЕ зависит
// от доставки письма: сценарий регистрирует и возвращает успех, а письмо
// уходит в фоне (см. Application/Abstractions/BackgroundJobs).
// ============================================================================
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}
