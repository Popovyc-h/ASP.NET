using AspNetCoreAuth;
using AspNetCoreAuth.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=app.db"));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
});

builder.Services.AddAuthentication().AddGoogle(options =>
{
    options.ClientId = builder.Configuration["Google:ClientId"]!;
    options.ClientSecret = builder.Configuration["Google:ClientSecret"]!;

    options.ClaimActions.MapJsonKey("avatar_url", "picture");
});

builder.Services.AddTransient<IClaimsTransformation, CompanyAdminClaimsTransformation>();

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.EnsureCreatedAsync();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/register", async (UserManager<IdentityUser> userManager, RegisterDto dto) =>
{
    var user = new IdentityUser { UserName = dto.Email, Email = dto.Email };

    var result = await userManager.CreateAsync(user, dto.Password);

    if (result.Succeeded) return Results.Ok();
    return Results.BadRequest(result.Errors);
});

app.MapGet("/signin-google-callback", async (SignInManager<IdentityUser> signInManager, UserManager<IdentityUser> userManager) =>
{
    var info = await signInManager.GetExternalLoginInfoAsync();
    if (info == null) return Results.Redirect("/login?error=true");

    var email = info.Principal.FindFirstValue(ClaimTypes.Email);

    if (string.IsNullOrWhiteSpace(email)) return Results.Redirect("/login?error=true");

    var user = await userManager.FindByEmailAsync(email);

    if (user == null)
    {
        user = new IdentityUser { UserName = email, Email = email };
        var createResult = await userManager.CreateAsync(user);
    
        if (!createResult.Succeeded)
            return Results.BadRequest(createResult.Errors);
    }

    var existingLogin = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);

    if (existingLogin == null)
    {
        var addLoginResult = await userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded)
            return Results.BadRequest(addLoginResult.Errors);
    }

    await signInManager.SignInAsync(user, isPersistent: false);

    return Results.Redirect("/dashboard");
});

app.Run();

public record RegisterDto(string Email, string Password);