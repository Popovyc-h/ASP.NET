using Internationalization;
using Internationalization.Features.Posts;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLocalization(options =>
    options.ResourcesPath = "Resources");

builder.Services.AddMemoryCache();
builder.Services.AddResponseCaching();

var app = builder.Build();

var supportedCultures = new[]
{
    new CultureInfo("en"),
    new CultureInfo("en-US"),
    new CultureInfo("uk"),
    new CultureInfo("uk-UA"),
};

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

app.UseResponseCaching();

app.MapGet("/test-loc", (IStringLocalizer<Messages> loc) => loc["PostNotFound"].Value);

app.MapPostEndpoints();

app.Run();
