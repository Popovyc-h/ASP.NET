using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace AspNetCoreAuth;

public class CompanyAdminClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var clone = principal.Clone();
        var newIdentity = (ClaimsIdentity)clone.Identity!;

        var email = principal.FindFirstValue(ClaimTypes.Email);

        if (!string.IsNullOrWhiteSpace(email))
        {
            if (email.EndsWith("@mycompany.com", StringComparison.OrdinalIgnoreCase))
                newIdentity.AddClaim(new Claim(ClaimTypes.Role, "Admin"));
        }

        return Task.FromResult(clone);
    }
}
