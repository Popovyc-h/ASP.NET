public enum MessageStatus { Pending, Sent, Failed }

public class OutgoingMessage
{
    public int Id { get; set; }
    public required string Channel { get; set; }      // viber або email
    public required string Recipient { get; set; }    // номер або адреса
    public string? Subject { get; set; }
    public required string Text { get; set; }
    public string? Html { get; set; }
    public MessageStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;
    public string RequestId { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime? SentAt { get; set; }
    public string? LastError { get; set; }
}

public interface IMessageSender
{
    Task SendAsync(OutgoingMessage message, CancellationToken cancellationToken);
}

// Сервіс відповів відмовою. Мережеві збої сюди не входять
public class SendException(string error, bool isPermanent) : Exception(error)
{
    public bool IsPermanent { get; } = isPermanent;
}