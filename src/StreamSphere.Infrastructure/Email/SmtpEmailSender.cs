using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StreamSphere.Application.Abstractions.Email;

namespace StreamSphere.Infrastructure.Email;

// ============================================================================
// SMTP-адаптер порта IEmailSender. Здесь только техника: подключение к
// почтовому серверу, MIME, таймауты. Ни одного бизнес-правила — «кому и зачем
// письмо» решает сценарий Application, этот класс лишь «отправить».
//
// МАКЕТ: пакет MailKit (или SmtpClient) не устанавливается — заглушки.
// При реализации: секция "Smtp": Host, Port, UserName, Password, From;
// секреты — только из переменных окружения/secret store, не из Git.
// Альтернативы: SendGrid/AWS SES через тот же порт IEmailSender —
// смена провайдера не затрагивает Application.
// ============================================================================
internal sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        // ПЛАН: создать SmtpClient/MailKit-клиент из конфигурации,
        // собрать MimeMessage (From из "Smtp:From"), отправить, закрыть соединение.
        // Ошибки доставки НЕ валят HTTP-сценарий: письмо уходит через
        // IBackgroundJobQueue с повторами (см. docs/optional-integrations.md).
        _logger.LogDebug("SendAsync to {To} with subject {Subject}", to, subject);
        throw new NotImplementedException("Отправка почты подключается при реализации (NuGet MailKit).");
    }
}
