using System.Net;
using System.Net.Mail;

namespace Notificaciones.Api.Services;

public sealed record EmailSendResult(bool Succeeded, string? ErrorCode);

public interface IEmailSender
{
    Task<EmailSendResult> SendAsync(string to, string subject, string htmlBody, string? textBody);
}

public sealed class SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<EmailSendResult> SendAsync(string to, string subject, string htmlBody, string? textBody)
    {
        var host = configuration["Smtp:Host"];
        var fromEmail = configuration["Smtp:FromEmail"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(fromEmail))
            return new EmailSendResult(false, "SMTP_NOT_CONFIGURED");

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail, configuration["Smtp:FromName"] ?? "Sistema AA01"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(to));
            if (!string.IsNullOrWhiteSpace(textBody))
                message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(textBody, null, "text/plain"));

            var port = configuration.GetValue<int>("Smtp:Port", 587);
            var timeout = configuration.GetValue<int>("Smtp:TimeoutMilliseconds", 15000);
            using var client = new SmtpClient(host, port)
            {
                EnableSsl = configuration.GetValue<bool>("Smtp:EnableSsl", true),
                Timeout = Math.Clamp(timeout, 3000, 60000),
                DeliveryMethod = SmtpDeliveryMethod.Network
            };
            var smtpUser = configuration["Smtp:User"];
            var smtpPassword = configuration["Smtp:Password"];
            if (!string.IsNullOrWhiteSpace(smtpUser))
                client.Credentials = new NetworkCredential(smtpUser, smtpPassword ?? string.Empty);

            await client.SendMailAsync(message);
            return new EmailSendResult(true, null);
        }
        catch (SmtpException ex)
        {
            logger.LogWarning("SMTP rechazó un envío. Tipo {ErrorType}; estado {StatusCode}.", ex.GetType().Name, ex.StatusCode);
            return new EmailSendResult(false, "SMTP_SEND_FAILED");
        }
        catch (Exception ex)
        {
            logger.LogWarning("No se pudo completar el envío SMTP. Tipo {ErrorType}.", ex.GetType().Name);
            return new EmailSendResult(false, "SMTP_SEND_FAILED");
        }
    }
}
