using System.Text.Json;
using System.Text.Json.Serialization;
using CodeVerifier.Delivery;
using CodeVerifier.Endpoints;
using CodeVerifier.Gateway;
using CodeVerifier.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite("Data Source=codes.db"));
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddOptions<GatewayOptions>()
    .BindConfiguration("TelegramGateway")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ViberOptions>()
    .BindConfiguration("Viber")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<EmailOptions>()
    .BindConfiguration("Email")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<GatewayClient>((services, http) =>
{
    var options = services.GetRequiredService<IOptions<GatewayOptions>>().Value;
    http.BaseAddress = new Uri(options.BaseUrl);
    http.DefaultRequestHeaders.Authorization = new("Bearer", options.Token);
    http.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddOpenApi();

builder.Services.AddHttpClient<ViberSender>((services, http) =>
{
    var options = services.GetRequiredService<IOptions<ViberOptions>>().Value;
    http.BaseAddress = new Uri(options.BaseUrl);
    http.DefaultRequestHeaders.Authorization = new("Bearer", options.Token);
});
builder.Services.AddKeyedTransient<IMessageSender>("viber", (s, _) => s.GetRequiredService<ViberSender>());
builder.Services.AddKeyedTransient<IMessageSender, EmailSender>("email");
builder.Services.AddHostedService<DeliveryService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapOpenApi();
app.MapScalarApiReference();
app.MapVerification();
app.MapGatewayReports();

app.Run();
