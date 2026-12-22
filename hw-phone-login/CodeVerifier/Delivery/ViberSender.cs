using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CodeVerifier.Delivery;

public class ViberSender(HttpClient client, IOptions<ViberOptions> options) : IMessageSender
{
    private static readonly JsonSerializerOptions SnakeCaseJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task SendAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        var opt = options.Value;

        var payload = new
        {
            recipients = new[] { message.Recipient },
            viber = new { sender = opt.ViberSender, text = message.Text, ttl = 300 },
            sms = new { sender = opt.SmsSender, text = message.Text },
            sequence_id = message.RequestId
        };

        using var response = await client.PostAsJsonAsync("message/send.json", payload, SnakeCaseJson, cancellationToken);

        var body = await response.Content.ReadFromJsonAsync<TurboResponse>(SnakeCaseJson, cancellationToken)
            ?? throw new SendException("EMPTY_RESPONSE", isPermanent: false);

        var recipient = body.ResponseResult?.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(recipient?.MessageId))
        {
            var reason = recipient?.ResponseStatus ?? body.ResponseStatus ?? "NO_MESSAGE_ID";
            var isPermanent = recipient?.ResponseCode is >= 400 and < 500;
            throw new SendException(reason, isPermanent);
        }
    }

    private record TurboResponse(int ResponseCode, string ResponseStatus, TurboRecipient[]? ResponseResult);
    private record TurboRecipient(int ResponseCode, string ResponseStatus, string? MessageId);
}
