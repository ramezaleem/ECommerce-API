using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using ECommerce.Application.Abstractions.Identity;

namespace ECommerce.Infrastructure.Identity;
public sealed class EmailSenderOptions
{
    public const string SectionName = "Email";
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
}
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSenderOptions _options;
    public SmtpEmailSender(IOptions<EmailSenderOptions> options) => _options = options.Value;
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if(string.IsNullOrWhiteSpace(_options.SmtpHost)||string.IsNullOrWhiteSpace(_options.FromAddress)||string.IsNullOrWhiteSpace(_options.Username)||string.IsNullOrWhiteSpace(_options.Password))
            throw new InvalidOperationException("SMTP email settings must be configured before registration.");
        using var mail = new MailMessage(_options.FromAddress, message.Recipient, message.Subject, message.TextBody ?? message.HtmlBody ?? string.Empty);
        using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort) { EnableSsl = true, Credentials = new NetworkCredential(_options.Username, _options.Password) };
        await client.SendMailAsync(mail, cancellationToken);
    }
}
