namespace ECommerce.Application.Abstractions.Identity;

/// <summary>
/// Sends an email through an infrastructure provider. Implementations must not log message bodies,
/// verification links, or reset tokens.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
