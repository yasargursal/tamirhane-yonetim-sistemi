using System.ComponentModel.DataAnnotations;
using Api.Data;
using Api.Data.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Auth;

public record LoginRequest(
    [Required, MaxLength(50)] string Username,
    [Required, MaxLength(128)] string Password);

public record MeResponse(Guid Id, string FullName, string Username, UserRole Role, string ShopName, string? ShopPhone);

public static class AuthEndpoints
{
    // Kullanıcı yoksa da bir şifre doğrulanır. Yoksa yanıt süresinden hangi kullanıcı adlarının kayıtlı olduğu anlaşılabilir.
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Giriş");
        group.MapPost("/login", LoginAsync).AllowAnonymous().RequireRateLimiting(AuthSetup.LoginRateLimit);
        group.MapPost("/logout", (HttpContext http) => http.SignOutAsync());
        group.MapGet("/me", GetMeAsync);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, AppDbContext db, PasswordHasher<User> hasher, HttpContext http)
    {
        var username = User.NormalizeUsername(request.Username);

        // Giriş yapılmadan dükkan bilinmez, bu yüzden dükkan filtresi kapatılır.
        var user = await db.Users.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(u => u.Username == username);
        var result = hasher.VerifyHashedPassword(user!, user?.PasswordHash ?? DummyHash, request.Password);

        if (user is not { IsActive: true } || result == PasswordVerificationResult.Failed)
            return Results.Problem("Kullanıcı adı veya şifre hatalı.", statusCode: StatusCodes.Status401Unauthorized);

        await http.SignInAsync(AuthSetup.CreatePrincipal(user));
        return Results.NoContent();
    }

    private static async Task<MeResponse> GetMeAsync(AppDbContext db, CurrentUser currentUser)
    {
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == currentUser.Id);
        var shop = await db.Shops.AsNoTracking().SingleAsync(); // filtre yalnızca kendi dükkanını bırakır
        return new MeResponse(user.Id, user.FullName, user.Username, user.Role, shop.Name, shop.Phone);
    }
}
