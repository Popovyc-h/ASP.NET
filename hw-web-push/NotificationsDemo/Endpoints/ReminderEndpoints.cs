using Microsoft.EntityFrameworkCore;
using NotificationsDemo.Models;

namespace NotificationsDemo.Endpoints;

public static class ReminderEndpoints
{
    public static void MapReminderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/reminders");

        group.MapPost("/", CreateReminder);
        group.MapGet("/", GetReminders);
        group.MapPost("/{id:int}/snooze", SnoozeReminder);
        group.MapPost("/{id:int}/done", MarkReminderDone);
    }

    private static async Task<IResult> CreateReminder(CreateReminderRequest request, AppDbContext db)
    {
        var message = request.Text?.Trim() ?? string.Empty;

        if (message.Length < 1 || message.Length > 200)
            return Results.BadRequest();

        if (request.InSeconds < 5 || request.InSeconds > 86400)
            return Results.BadRequest();

        var dueAt = DateTimeOffset.UtcNow.AddSeconds(request.InSeconds);

        var newReminder = new Reminder
        {
            UserId = request.UserId,
            Text = message,
            DueAt = dueAt,
            SentAt = null,
            DoneAt = null
        };

        db.Reminders.Add(newReminder);
        await db.SaveChangesAsync();
        return Results.Created($"/reminders/{newReminder.Id}", new { id = newReminder.Id, dueAt = newReminder.DueAt });
    }

    private static async Task<IResult> GetReminders(int userId, AppDbContext db, CancellationToken ct)
    {
        var reminders = await db.Reminders
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .ToListAsync(ct);

        var result = reminders
            .OrderBy(r => r.DueAt)
            .Select(r => new
            {
                id = r.Id,
                text = r.Text,
                dueAt = r.DueAt,
                sentAt = r.SentAt,
                doneAt = r.DoneAt,
                status = r.DoneAt != null ? "Done" : r.SentAt != null ? "Sent" : "Pending"
            });

        return Results.Ok(result);
    }

    private static async Task<IResult> SnoozeReminder(int id, AppDbContext db, CancellationToken ct, IConfiguration config)
    {
        var reminder = await db.Reminders.FirstOrDefaultAsync(r => r.Id == id, ct);

        if (reminder is null) return Results.NotFound();
        
        var now = DateTimeOffset.UtcNow;
        var snoozeSeconds = config.GetValue<int?>("Reminders:SnoozeSeconds") ?? 300;

        reminder.DueAt = now.AddSeconds(snoozeSeconds);
        reminder.SentAt = null;

        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> MarkReminderDone(int id, AppDbContext db, CancellationToken ct)
    {
        var reminder = await db.Reminders.FirstOrDefaultAsync(r => r.Id == id, ct);

        if (reminder is null) return Results.NotFound();

        reminder.DoneAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    public record CreateReminderRequest(int UserId, string? Text, int InSeconds);
}
