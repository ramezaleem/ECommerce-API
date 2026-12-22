namespace ECommerce.Application.Abstractions.Identity;

/// <summary>Email content passed to an infrastructure sender; it may contain private or one-time data.</summary>
public sealed class EmailMessage
{
    public EmailMessage(string recipient, string subject, string? textBody = null, string? htmlBody = null)
    {
        if (string.IsNullOrWhiteSpace(recipient))
            throw new ArgumentException("A recipient is required.", nameof(recipient));
        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("A subject is required.", nameof(subject));
        if (string.IsNullOrWhiteSpace(textBody) && string.IsNullOrWhiteSpace(htmlBody))
            throw new ArgumentException("A text or HTML body is required.", nameof(textBody));

        Recipient = recipient;
        Subject = subject;
        TextBody = textBody;
        HtmlBody = htmlBody;
    }

    public string Recipient { get; }
    public string Subject { get; }
    public string? TextBody { get; }
    public string? HtmlBody { get; }
}
