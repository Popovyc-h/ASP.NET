using CodeVerifier.Gateway;
using CodeVerifier.Models;
using CodeVerifier.Verification;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace CodeVerifier.Endpoints;

public static class GatewayReports
{
    public static void MapGatewayReports(this WebApplication app)
    {
        app.MapPost("/webhooks/telegram-gateway", async (
            HttpRequest request, AppDbContext db,
            IOptions<GatewayOptions> options, CancellationToken ct) =>
        {
            // Підпис рахується за тілом як є, тому спершу читаємо байти
            using var buffer = new MemoryStream();
            await request.Body.CopyToAsync(buffer, ct);
            var body = buffer.ToArray();

            var timestamp = request.Headers["X-Request-Timestamp"].ToString();
            var signature = request.Headers["X-Request-Signature"].ToString();
            if (!GatewaySignature.IsValid(options.Value.Token, timestamp, body, signature))
                return Results.Unauthorized();

            // Старий звіт із правильним підписом теж відкидаємо: захист від повторного надсилання
            if (!long.TryParse(timestamp, out var sentAt)
                || Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - sentAt) > 300)
                return Results.Unauthorized();

            var report = JsonSerializer.Deserialize<RequestStatus>(body, GatewayClient.Json)!;
            var verification = await db.Verifications
                .FirstOrDefaultAsync(v => v.RequestId == report.RequestId, ct);

            // Звіт випередив збереження запису: 503 змусить Gateway повторити його
            if (verification is null)
                return Results.StatusCode(503);

            // Звіти можуть прийти не по черзі, тому статус лише просувається вперед
            if (Rank(report.DeliveryStatus?.Status) > Rank(verification.DeliveryStatus))
                verification.DeliveryStatus = report.DeliveryStatus!.Status;

            if (string.Equals(report.DeliveryStatus?.Status, "expired", StringComparison.OrdinalIgnoreCase)
            && verification.VerifiedAt is null
            && verification.Channel == Channel.Telegram)
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                
                var fresh = await db.Verifications
                .FirstOrDefaultAsync(v => v.Id == verification.Id && v.VerifiedAt == null && v.Channel == Channel.Telegram, ct);
                
                if (fresh is not null)
                {
                    var code = OwnCode.Create(options.Value.CodeLength);
                    fresh.CodeHash = OwnCode.Hash(fresh.Id, code);
                    fresh.ExpiresAt = DateTime.UtcNow.AddSeconds(options.Value.TtlSeconds);
                    fresh.Channel = Channel.Viber;

                    db.Messages.Add(new OutgoingMessage
                    {
                        Channel = "viber",
                        Recipient = fresh.Phone.TrimStart('+'),
                        Text = $"Код підтвердження: {code}"
                    });

                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                }
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok();
        });
    }

    private static int Rank(string? status) => status switch
    {
        "sent" => 1,
        "delivered" => 2,
        "read" => 3,
        "expired" or "revoked" => 4,
        _ => 0
    };
}
