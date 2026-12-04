using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Identity2Fa.Services;

public class JwtTokenService : ITokenService
{
    public string GenerateAccessToken(AppUser user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("2EYjdOLLLJORqI2IPsCse/tL0sd2WQq1OmeWxfiZPhJZDUK6R7BJnc3sZPz1sFOs"));
        var cred = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new (JwtRegisteredClaimNames.Sub, user.Id),
            new (JwtRegisteredClaimNames.Name, user.UserName ?? string.Empty),
            new (JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),

            new ("purpose", "access")
        };

        var token = new JwtSecurityToken(
            issuer: "Identity2FaApi",
            audience: "Identity2FaClient",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: cred);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateShortTwoFactorToken(string userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("2EYjdOLLLJORqI2IPsCse/tL0sd2WQq1OmeWxfiZPhJZDUK6R7BJnc3sZPz1sFOs"));
        var cred = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new (JwtRegisteredClaimNames.Sub, userId),

            new ("purpose", "2fa_challenge")
        };

        var token = new JwtSecurityToken(
            issuer: "Identity2FaApi",
            audience: "Identity2FaClient",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: cred);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string? ValidateShortTwoFactorToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        try
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidIssuer = "Identity2FaApi",
                ValidAudience = "Identity2FaClient",
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("2EYjdOLLLJORqI2IPsCse/tL0sd2WQq1OmeWxfiZPhJZDUK6R7BJnc3sZPz1sFOs"))
            };

            var principal = new JwtSecurityTokenHandler().ValidateToken(token, validationParameters, out _);
            var purpose = principal.FindFirst("purpose")?.Value;

            if (purpose != "2fa_challenge")
                return null;

            var userId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userId))
                return null;

            return userId;
        }
        catch(Exception ex)
        {
            return null;
        }
    }
}
