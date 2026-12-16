using Microsoft.AspNetCore.SignalR;
using WebChat.Hubs;
using WebChat.Models;
using WebChat.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<PresenceTracker>();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHub<ChatHub>("/hub/chat");

app.MapPost("/api/announce", async (AnnounceRequest request, IHubContext<ChatHub, IChatClient> hubContext) =>
{
    if (string.IsNullOrWhiteSpace(request.Text))
        return Results.BadRequest();

    if (string.IsNullOrWhiteSpace(request.Room))
        await hubContext.Clients.All.ReceiveMessage(ChatMessage.CreateSystem($"[Оголошення] {request.Text.Trim()}"));
    else
        await hubContext.Clients.Group(request.Room.Trim()).ReceiveMessage(ChatMessage.CreateSystem($"[Оголошення] {request.Text.Trim()}"));

    return Results.Ok();
});

app.Run();
