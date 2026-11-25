namespace WebApplication1.Features.RefreshTokens;

public class RefreshToken
{
    public string Token { get; set; } = string.Empty;
    public int UserId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
