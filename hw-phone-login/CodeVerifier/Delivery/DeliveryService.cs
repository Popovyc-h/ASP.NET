using CodeVerifier.Models;
using Microsoft.EntityFrameworkCore;

namespace CodeVerifier.Delivery;

public class DeliveryService(IServiceScopeFactory scopeFactory, ILogger<DeliveryService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await DeliverDueAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Обробка черги не вдалася");
            }
        }
    }

    private async Task DeliverDueAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;

        // TODO: взяти Pending, у яких NextAttemptAt <= now
        var pendings = await db.Messages.Where(p => p.Status == MessageStatus.Pending && p.NextAttemptAt <= now).ToListAsync(cancellationToken);

        // TODO: відправити через GetRequiredKeyedService<IMessageSender>(message.Channel)
        foreach (var message in pendings)
        {
            var sender = scope.ServiceProvider.GetRequiredKeyedService<IMessageSender>(message.Channel);

            // TODO: успіх -> Sent; постійна відмова або скінчились паузи -> Failed; інакше наступна спроба
            try
            {
                await sender.SendAsync(message, cancellationToken);

                message.Status = MessageStatus.Sent;
                message.SentAt = now;
                message.Attempts++;
                message.LastError = null;
                if (message.Channel == "viber") message.Text = "";
            }
            catch (SendException ex)
            {
                if (ex.IsPermanent == true)
                {
                    message.Status = MessageStatus.Failed;
                    message.Attempts++;
                    message.LastError = ex.Message;
                    if (message.Channel == "viber") message.Text = "";
                }
                else
                {
                    message.Attempts++;
                    message.LastError = ex.Message;
                    int[] delays = [3, 10, 30];

                    if (message.Attempts > delays.Length)
                    {
                        message.Status = MessageStatus.Failed;
                        if (message.Channel == "viber") message.Text = "";
                    }
                    else
                        message.NextAttemptAt = now.AddSeconds(delays[message.Attempts - 1]);
                }
            }
            catch (HttpRequestException requestEx)
            {
                message.Attempts++;
                message.LastError = requestEx.Message;
                int[] delays = [3, 10, 30];
                if (message.Attempts > delays.Length)
                {
                    message.Status = MessageStatus.Failed;
                    if (message.Channel == "viber") message.Text = "";
                }
                else
                    message.NextAttemptAt = now.AddSeconds(delays[message.Attempts - 1]);
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}