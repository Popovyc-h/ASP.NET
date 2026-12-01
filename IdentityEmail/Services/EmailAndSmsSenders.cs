using Microsoft.AspNetCore.Identity;
using System.Threading.Channels;

namespace IdentityEmail.Services;

public class DevEmailSender(ILogger<DevEmailSender> logger, ChannelWriter<EmailMessage> writer) : IEmailSender<AppUser>
{
    public async Task SendConfirmationLinkAsync(AppUser user, string email, string confirmationLink)
    {
        var message = new EmailMessage(email, "Підтвердження email", confirmationLink);

        logger.LogWarning(
            "[DEV EMAIL] Confirmation -> {Email}\nLink: {Link}",
            email, confirmationLink);

        await writer.WriteAsync(message);
    }

    public async Task SendPasswordResetLinkAsync(AppUser user, string email, string resetLink)
    {
        var message = new EmailMessage(email, "Скидання пароля", resetLink);

        logger.LogWarning(
            "[DEV EMAIL] Password Reset -> {Email}\nLink: {Link}",
            email, resetLink);

        await writer.WriteAsync(message);
    }

    public async Task SendPasswordResetCodeAsync(AppUser user, string email, string resetCode)
    {
        var message = new EmailMessage(email, "Код скидання пароля", resetCode);

        logger.LogWarning(
            "[DEV EMAIL] Password Reset Code -> {Email}\nCode: {Code}",
            email, resetCode);

        await writer.WriteAsync(message);
    }
}

public interface ISmsSender
{
    Task SendSmsAsync(string phoneNumber, string message);
}

public class DevSmsSender(ILogger<DevSmsSender> logger) : ISmsSender
{
    public Task SendSmsAsync(string phoneNumber, string message)
    {
        logger.LogWarning("[DEV SMS] To: {Phone} | {Message}", phoneNumber, message);
        return Task.CompletedTask;
    }
}
