using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Threading.Channels;

namespace IdentityEmail.Services;

public class EmailBackgroundSender(ChannelReader<EmailMessage> reader) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var msg in reader.ReadAllAsync(stoppingToken))
        {
            var message = new MimeMessage();

            message.From.Add(MailboxAddress.Parse("test@exempl.com"));
            message.To.Add(MailboxAddress.Parse(msg.To));
            message.Subject = msg.Subject;
            message.Body = new TextPart("plain") { Text = msg.Body };

            await using var client = new SmtpClient();
            await client.ConnectAsync("localhost", 1025, SecureSocketOptions.None, stoppingToken);
            await client.SendAsync(message, stoppingToken);
            await client.DisconnectAsync(true, stoppingToken);
        }
    }
}
