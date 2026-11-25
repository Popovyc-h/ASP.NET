using Microsoft.AspNetCore.Identity;
using WebApplication1.Features.Notes;
using WebApplication1.Features.RefreshTokens;
using WebApplication1.Features.Users;

namespace WebApplication1.Features.Stores;

public class Store
{
    public List<User> Users = new();
    public List<Note> Notes = new();
    public List<RefreshToken> RefreshTokens = new();

    public Store()
    {
        var hasher = new PasswordHasher<User>();

        var user1 = new User { Id = 1, UserName = "User1" };
        user1.PasswordHash = hasher.HashPassword(user1, "Password123");

        var user2 = new User { Id = 1, UserName = "User2" };
        user1.PasswordHash = hasher.HashPassword(user2, "Password123");

        Users.AddRange(user1, user2);
    }
}
