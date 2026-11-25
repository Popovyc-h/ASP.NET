using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using WebApplication1.Features.Notes;
using WebApplication1.Features.Services;
using WebApplication1.Features.Stores;
using WebApplication1.Features.Users;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<Store>();

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIss = builder.Configuration["Jwt:Issuer"];
var jwtAud = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Invalid JWT key");

if (string.IsNullOrWhiteSpace(jwtIss))
    throw new InvalidOperationException("Invalid JWT iss");

if (string.IsNullOrWhiteSpace(jwtAud))
    throw new InvalidOperationException("Invalid JWT aud");

builder.Services.AddSingleton<JwtService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIss,
            ValidateAudience = true,
            ValidAudience = jwtAud,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(5)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/login", (LoginRequest request, Store store, JwtService jwtService) =>
{
    var user = store.Users.FirstOrDefault(u => u.UserName == request.UserName);
    
    if (user == null) return Results.Unauthorized();

    var hasher = new PasswordHasher<User>();
    var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

    if (result == PasswordVerificationResult.Failed) return Results.Unauthorized();

    var access = jwtService.GenerateToken(user);
    var refresh = jwtService.GenerateRefreshToken(user.Id);

    store.RefreshTokens.Add(refresh);

    return Results.Ok(new { access, refresh.Token });
});

app.MapPost("/refresh", (RefreshRequest request, Store store, JwtService jwtService) =>
{
    var refreshToken = store.RefreshTokens.FirstOrDefault(t => request.RefreshToken == t.Token);

    if (refreshToken == null || refreshToken.ExpiresAt < DateTime.UtcNow)
        return Results.Unauthorized();

    var user = store.Users.FirstOrDefault(u => u.Id == refreshToken.UserId);

    if (user == null)
        return Results.Unauthorized();

    store.RefreshTokens.Remove(refreshToken);

    var newRefresh = jwtService.GenerateRefreshToken(user.Id);
    var newAccess = jwtService.GenerateToken(user);

    store.RefreshTokens.Add(newRefresh);

    return Results.Ok(new { newRefresh, newAccess });
});

var notes = app.MapGroup("/notes").RequireAuthorization();

notes.MapPost("/", (Store store, CreateNoteRequest noteRequest, ClaimsPrincipal user) =>
{
    int id = 0;

    if (store.Notes.Count == 0)
        id = 1;
    else
        id = store.Notes.Max(n => n.Id) + 1;

    var note = new Note
    {
        Id = id,
        Title = noteRequest.Title,
        Content = noteRequest.Content,
        OwnerId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier))
    };

    store.Notes.Add(note);

    return Results.Created($"/notes/{note.Id}", note);
});

notes.MapPut("/{id}", (Store store, int id, ClaimsPrincipal user, UpdateNoteRequest request) =>
{
    var note = store.Notes.FirstOrDefault(n => n.Id == id);
    var userId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier));

    if (note == null)
        return Results.NotFound();

    if (note.OwnerId != userId)
        return Results.Forbid();

    note.Title = request.Title;
    note.Content = request.Content;

    return Results.Ok(note);
});

notes.MapDelete("/{id}", (Store store, int id, ClaimsPrincipal user) =>
{
    var note = store.Notes.FirstOrDefault(n => n.Id == id);
    var userId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier));

    if (note == null)
        return Results.NotFound();

    if (note.OwnerId != userId)
        return Results.Forbid();

    store.Notes.Remove(note);

    return Results.NoContent();
});

notes.MapGet("/", (Store store, ClaimsPrincipal user) =>
{
    var userId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier));
    var notes = store.Notes.FindAll(n => n.OwnerId == userId);

    return Results.Ok(notes);
});

notes.MapGet("/{id}", (Store store, int id, ClaimsPrincipal user) =>
{
    var note = store.Notes.FirstOrDefault(n => n.Id == id);
    var userId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier));

    if (note == null)
        return Results.NotFound();

    if (note.OwnerId != userId)
        return Results.Forbid();

    return Results.Ok(note);
});

app.Run();

public record LoginRequest(string UserName, string Password);
public record RefreshRequest(string RefreshToken);
public record UpdateNoteRequest(string Title, string Content);
public record CreateNoteRequest(string Title, string Content);
