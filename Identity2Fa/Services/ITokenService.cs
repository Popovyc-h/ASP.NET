namespace Identity2Fa.Services;

public interface ITokenService
{
    public string GenerateShortTwoFactorToken(string userId);
    public string? ValidateShortTwoFactorToken(string token);
    public string GenerateAccessToken(AppUser user);
}
