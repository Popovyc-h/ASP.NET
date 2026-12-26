using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;

namespace Internationalization.Features.Posts;

public static class PostsEndpoints
{
    private static List<Post> _posts = new();
    private static int _nextId = 1;

    public static void MapPostEndpoints(this IEndpointRouteBuilder app)
    {
        var posts = app.MapGroup("/posts");

        posts.MapGet("/", (IMemoryCache cache) =>
        {
            const string cacheKey = "posts:all";

            if (!cache.TryGetValue(cacheKey, out List<Post>? postsList))
            {
                postsList = _posts.ToList();
                cache.Set(cacheKey, postsList, TimeSpan.FromSeconds(30));
            }

            return Results.Ok(postsList);
        }).WithMetadata(new ResponseCacheAttribute { Duration = 30, VaryByHeader = "Accept-Language" });

        posts.MapGet("/{id:int}", (int id, IStringLocalizer<Messages> loc) =>
        {
            var post = _posts.FirstOrDefault(p => p.Id == id);

            if (post == null) return Results.NotFound(new { message = loc["PostNotFound"].Value });

            return Results.Ok(post);
        });

        posts.MapPost("/", (CreatePostRequest request, IStringLocalizer<Messages> loc, IMemoryCache cache) =>
        {
            if (string.IsNullOrWhiteSpace(request.Title)) return Results.BadRequest(new { message = loc["TitleRequired"].Value });

            var post = new Post
            {
                Id = _nextId++,
                Title = request.Title,
                Content = request.Content,
                CreatedAt = DateTime.UtcNow
            };

            _posts.Add(post);
            
            cache.Remove("posts:all");

            return Results.Created($"/posts/{post.Id}", new { message = loc["PostCreated"].Value, post });
        });
    }
}
