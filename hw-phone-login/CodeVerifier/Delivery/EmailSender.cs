using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Net;

namespace CodeVerifier.Delivery;

public class EmailSender(IOptions<EmailOptions> options) : IMessageSender
{
    public async Task SendAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        var opt = options.Value;

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(opt.FromName, opt.FromAddress));
        mime.To.Add(MailboxAddress.Parse(message.Recipient));
        mime.Subject = message.Subject ?? "Виконано вхід";

        var body = new BodyBuilder
        {
            TextBody = message.Text,
            HtmlBody = message.Html ?? $"<p>{WebUtility.HtmlEncode(message.Text)}</p>"
        };
        mime.Body = body.ToMessageBody();

        using var smtp = new SmtpClient();
        var security = opt.Security.Equals("None", StringComparison.OrdinalIgnoreCase)
            ? SecureSocketOptions.None
            : SecureSocketOptions.StartTls;

        try
        {
            await smtp.ConnectAsync(opt.Host, opt.Port, security, cancellationToken);
            await smtp.SendAsync(mime, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);
        }
        catch (SmtpCommandException ex) when ((int)ex.StatusCode >= 500)
        {
            throw new SendException(ex.Message, isPermanent: true);
        }
    }
}
