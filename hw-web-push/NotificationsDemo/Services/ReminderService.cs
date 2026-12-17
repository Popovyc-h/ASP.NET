using Microsoft.EntityFrameworkCore;
using NotificationsDemo.Models;
namespace NotificationsDemo.Services;

public class ReminderService(IServiceScopeFactory scopeFactory, ILogger<ReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTimeOffset.UtcNow;

                var candidates = await db.Reminders.Where(r => r.SentAt == null && r.DoneAt == null).ToListAsync(stoppingToken);
                var reminders = candidates.Where(r => r.DueAt <= now).ToList();

                if (reminders.Count == 0) continue;

                var pushSender = scope.ServiceProvider.GetRequiredService<WebPushSender>();

                foreach (var reminder in reminders)
                {
                    await pushSender.SendAsync(reminder.UserId, new { reminderId = reminder.Id, body = reminder.Text }, stoppingToken);
                    reminder.SentAt = now;
                }

                await db.SaveChangesAsync(stoppingToken);
            }
            catch(Exception ex)
            {
                logger.LogError(ex, "Error while processing reminders");
            }
        }
    }
}
